using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Buffs;

namespace Amberline.Simulation.Spells;

/// <summary>
/// Protocol adapter for the shared spell/effect boundary. Spell code owns
/// ordering and state; this adapter only builds the verified packets and puts
/// them on the match queue. The callbacks are required so a production match
/// cannot silently drop stat or allocation work.
/// </summary>
public sealed class ProtocolSpellEffectSink : ISpellEffectSink
{
    private readonly ICombatPacketQueue _queue;
    private readonly ReplicationSyncCounter _syncIds;
    private readonly NavigationBounds _bounds;
    private readonly Func<double, double, double> _height;
    private readonly Func<UnitType, uint> _allocate;
    private readonly Action<Entity> _sendStats;
    private readonly Action<Entity> _sendCombatState;
    private readonly Action<OriannaBallReplication, bool>? _updateBall;
    private readonly Action<uint>? _removeBall;
    private readonly Func<uint, bool>? _isBallNoRender;
    private readonly GameData _data;
    private Dictionary<uint, string>? _spellNamesByHash;

    public ProtocolSpellEffectSink(
        ICombatPacketQueue queue,
        ReplicationSyncCounter syncIds,
        NavigationBounds bounds,
        Func<double, double, double> height,
        Func<UnitType, uint> allocate,
        Action<Entity> sendStats,
        Action<OriannaBallReplication, bool>? updateBall = null,
        Action<uint>? removeBall = null, GameData? data = null,
        Func<uint, bool>? isBallNoRender = null,
        Action<Entity>? sendCombatState = null)
    {
        _queue = queue ?? throw new ArgumentNullException(nameof(queue));
        _syncIds = syncIds ?? throw new ArgumentNullException(nameof(syncIds));
        _bounds = bounds;
        _height = height ?? throw new ArgumentNullException(nameof(height));
        _allocate = allocate ?? throw new ArgumentNullException(nameof(allocate));
        _sendStats = sendStats ?? throw new ArgumentNullException(nameof(sendStats));
        _sendCombatState = sendCombatState ?? _sendStats;
        _updateBall = updateBall;
        _removeBall = removeBall;
        _isBallNoRender = isBallNoRender;
        _data = data ?? GameData.Default;
    }

    /// <inheritdoc/>
    public int CastHooksMark() => _queue is Amberline.Network.Replication.ReplicationDelivery delivery ? delivery.CastHooksMark() : -1;

    /// <inheritdoc/>
    public void HoldCastHooks(Entity caster, int mark)
    {
        if (mark >= 0 && _queue is Amberline.Network.Replication.ReplicationDelivery delivery) delivery.HoldCastHooks(caster.NetId, mark);
    }

    public bool IsReferenceReady(Entity unit) => unit.UnitType is not (UnitType.Minion or UnitType.Monster) || unit.Created;

    public void SendCast(Entity caster, SpellCastInfo info, long casterPositionSyncId = 0, bool missileOnlyForCaster = false)
    {
        // A cast replaces the client's current SpellCaster and force-stops the attack's, which plays the cast frame of a swing
        // the server dropped. Tell the client first. Whatever swing is left is no longer the current SpellCaster, so a later drop
        // of it sends nothing and no stop can find the spell's own missile.
        // Patch 150: the spell a BuffOnPreAttack hook casts in the swing's place (BBSkipNextAutoAttack) comes with a 0x11 stop, swing dropped or
        // not. Riot's 1.0.0.150/151 replays: right before the answer for Garen's Decisive Strike (154 of 154), Leona's Shield of Daybreak
        // (173 of 173), Renekton's Ruthless Predator (174 of 174) and Xin Zhao's Three Talon Strike (938 of 939), right before Twisted Fate's
        // cards too (259 of 259, 121 of them 0x11 and 138 0x03: what picks the 0x03 is not known), and in the same step after the answer of an
        // instacast, Trundle's Chomp (158 of 163).
        var replacesSwing = caster.SkipNextAutoAttack && caster.UnitType == UnitType.Hero;
        var instacast = IsInstacast(info);
        if (replacesSwing && !instacast) SendReplacedSwingStop(caster);
        else if (caster.ClientSwingDropped) SendStopAttack(caster);
        // Batch 899: an instacast replaces nothing. The client hands it to TryCastInstaSpell while the current SpellCaster
        // is an auto attack, and that routine creates and stops no SpellCaster (batch 575), so the swing stays the
        // client's current SpellCaster and a drop of it after this cast still has to be told (Playful/Trickster's own BBCancelAutoAttack).
        if (!instacast) caster.ClientSwingMissileNetId = 0;
        // Batch 400 (owner finding, 27 October 2026: Fiddlesticks cannot move while Dark Wind's crows bounce). A missile-only child (batch 393)
        // reaches its caster's own client as the 0x41 alone, which builds no SpellCaster (the 0x41 handler runs
        // the cast routine, and that builds none). Only a SpellCaster's Stop asks IsCancelBlocked
        // (the caster's stop routine), so that send opens no windup and no channel on the server
        // either. Reconstruction (batch 400): follows the batch 393 choice that the caster's client gets the missile alone.
        if (!missileOnlyForCaster) NoteCastWindup(caster, info);
        info = WithSpellNetId150(WithSelfTarget150(caster, WithDesignerTimes150(info)), answer: true);
        if (caster.UnitType == UnitType.Hero && info.Slot < ChampionSlots) _lastSlotCasts[(caster.NetId, info.Slot)] = info;
        if (_queue is IReplicationIntentQueue typed)
        {
            typed.EnqueueCast(new SpellCastReplicationMessage(
                caster.NetId, info, checked((int)casterPositionSyncId), missileOnlyForCaster));
        }
        else Enqueue(SpellPackets.CastSpellAnswer(caster.NetId, info,
            checked((int)casterPositionSyncId)));
        if (replacesSwing && instacast) SendReplacedSwingStop(caster);
    }

    private void SendReplacedSwingStop(Entity caster)
    {
        if (CombatPackets.StopAttack(caster, replaced: true) is { } packet) Enqueue(packet);
    }

    /// <summary>The champion slots (Q, W, E, R) whose last cast answer <see cref="SendEndChargeCast"/> can send again.</summary>
    private const int ChampionSlots = 4;

    /// <summary>The last cast answer of each hero's champion slot, as sent (<see cref="SendCast"/>).</summary>
    private readonly Dictionary<(uint Caster, byte Slot), SpellCastInfo> _lastSlotCasts = [];

    public void SendEndChargeCast(Entity caster, int slot, Position2 aim)
    {
        if (slot is < 0 or >= ChampionSlots || !_lastSlotCasts.TryGetValue((caster.NetId, (byte)slot), out var info)) return;
        if (!IsReferenceReady(caster)) return;
        var at = new Position3(caster.Position.X, _height(caster.Position.X, caster.Position.Z), caster.Position.Z);
        var target = new Position3(aim.X, _height(aim.X, aim.Z), aim.Z);
        Enqueue(SpellPackets.CastSpellAnswerEndCharge(caster.NetId, info with { TargetPosition = target, LaunchPosition = at }));
    }

    /// <summary>
    /// Batch 582 (owner finding 25, "Gragas R has two barrels, only sometimes"): an Instacast child that launches a missile reaches every view as
    /// its missile's creation 0x41 alone, never as a cast answer too. Evidence: the client's cast routine hands
    /// a cast answer straight to the cast routine (which builds the missile) when the spellbook's current
    /// SpellCaster is not an attack (the caster's isAutoAttack byte), the new cast is neither an
    /// attack nor channelled (the cast info's flags) and its slot is an extra slot above 41 other than 51. Only with no such caster does the answer
    /// go to the instant-cast routine, which builds no missile. The 0x41 handler always builds one, and DoCast's check for a missile id
    /// that already exists runs only when the facade's flag is set, the value <c>SetSpectatorMode</c> takes, so a player client keeps both.
    /// Gragas's <c>GragasExplosiveCaskBoom</c> (Instacast, homing) is cast at R's cast frame, while R's SpellCaster may still be current on the client:
    /// two barrels whenever the answer arrives before that caster ends. Reconstruction: what retail's server sent for these children is not in the
    /// client; the missile packet alone builds exactly one object in both client states. The child's own cast sound (sound event 8 in
    /// the instant-cast routine) no longer plays when no caster is current; DoCast plays none in either path.
    /// </summary>
    public void SendInstantMissileCast(Entity caster, SpellCastInfo info)
    {
        // No cast answer replaces the client's current SpellCaster (the 0x41 builds none), so a dropped swing needs no stop here (SendCast).
        info = WithSpellNetId150(info);
        info = WithDesignerTimes150(info);
        if (_queue is IReplicationIntentQueue typed)
        {
            typed.EnqueueCast(new SpellCastReplicationMessage(caster.NetId, info, MissileOnly: true));
            return;
        }
        // Plain replay has no per-view tracking: the creation 0x41 that follows is sent as it is.
    }

    /// <summary>
    /// The cast packet starts the client's <c>SpellCaster</c>, whose cast frame comes <c>DesignerCastTime + ExtraCastTime</c> after it
    /// arrives; until then a spell with <c>CantCancelWhileWindingUp</c> refuses a plain Stop, and from that cast frame to its
    /// mTimeSpellEnd a spell with <c>CantCancelWhileChanneling</c> does (<see cref="SpellWindup"/>). Every spell path ends in this
    /// method, so the hero's order gate is read off the wire and not off each module's own state.
    /// </summary>
    private void NoteCastWindup(Entity caster, SpellCastInfo info)
    {
        if (caster.UnitType != UnitType.Hero) return;
        var castFrame = (double)info.DesignerCastTime + info.ExtraCastTime;
        if (!(castFrame > 0.0)) return;
        _spellNamesByHash ??= SpellNamesByHash();
        if (!_spellNamesByHash.TryGetValue(info.SpellHash, out var name)) return;
        if (_data.SpellHasUncancellableWindup(name)) SpellWindup.Begin(caster, castFrame);
        // The channel opens at the cast frame and closes at the packet's mTimeSpellEnd, ExtraCastTime + DesignerTotalTime (batch 246).
        // - The cast frame opens it only when the cast routine returned 1, the spell's
        //   ChannelDuration (the channel duration) is above zero and the caster's auto-attack byte is 0. That byte is the cast info's isAutoAttack (copied
        //   8 bytes up; bit 0 of the packet's flags), so an auto-attack cast never opens the channel refusal (batch 220 read the
        //   function without that test). No shipped swing has a ChannelDuration (GoldCardPreAttack's is 0): only a BuildingBlocks child attack
        //   that carries one changes.
        // - The caster's update sets the channel flag again and stops the caster once the clock passes its end time,
        //   the mTimeSpellEnd InitSpell stamped from the packet. Every channel sender's total is cast + ChannelDuration
        //   (BbChampionModule.Channelled, SummonersRecall), so the old floor of the channel length (a port guard) is gone; a sender with a
        //   short total is fixed at the sender, not here.
        // A script with no ChannelDuration (Nidalee's NidaleeTakedownAttack carries CantCancelWhileChanneling but no global) never channels,
        // so its total time is no hold (batch 178).
        var channel = _data.SpellChannelDuration(name);
        if (channel > 0.0 && (info.Flags & 0x01) == 0 && _data.SpellHasUncancellableChannel(name))
            SpellWindup.BeginChannel(caster, castFrame, info.ExtraCastTime + info.DesignerTotalTime,
                _data.Spell(name).RawFlag("SpellData*CannotBeSuppressed"));
    }

    /// <summary>
    /// The designer cast and total times Riot's 1.0.0.150 server put in a spell's cast answer (LoLReplay replays of October 2012, 21 spells
    /// checked against the records: Overdrive 0.404/1.246, PowerFist 0.522/1.533, AspectOfTheCougar 0.529/2.0, Pounce, Swipe, Volley and
    /// EzrealEssenceFlux 0.25/1.0): the record's OverrideCastTime when not 0, else SpellDelayCastTime 0.5 x (1 + DelayCastOffsetPercent), and
    /// SpellDelayTotalTime 2.0 x (1 + DelayTotalTimePercent) (the client's defaults: the 150 release ships no GlobalSpellData, see
    /// GameData.DesignerTotalTime). Instacast changes neither (the server's own cast delay stays 0 for it). An attack (flags bit 0) and a
    /// spell with a ChannelDuration (BbChampionModule.Channelled, SummonersRecall: Recall 0.5/8.5, Galio R 0.25/2.25 as Riot's) keep the times
    /// their sender wrote.
    /// The server's windup and channel gates read the times before this (NoteCastWindup), which only differ for an Instacast spell, whose
    /// answer the client hands to its instant-cast routine without a SpellCaster (batch 575).
    /// </summary>
    private SpellCastInfo WithDesignerTimes150(SpellCastInfo info)
    {
        if ((info.Flags & 0x01) != 0) return info;
        _spellNamesByHash ??= SpellNamesByHash();
        if (!_spellNamesByHash.TryGetValue(info.SpellHash, out var name)) return info;
        var channel = _data.SpellChannelDuration(name);
        // A channel whose sender wrote its times (BbChampionModule.Channelled, SummonersRecall) keeps them. An Instacast spell with a
        // ChannelDuration of its own has no such sender and left 0: Fiddlesticks' Drain (Instacast, ChannelDuration 6, casts DrainChannel)
        // went out as 0 / 0.25. Riot's answers for it are 0.25 / 6.25 (44 of 44 in the 150/151 replays), the same record cast time and
        // cast + ChannelDuration total as its other channels (Crowstorm 0.25/1.75, AbsoluteZero 0.25/3.25, DrainChannel 0.25/5.25).
        if (channel > 0.0 && info.DesignerCastTime != 0f) return info;
        SpellData spell;
        try { spell = _data.Spell(name); }
        catch (InibinException) { return info; }
        double Number(string key) => spell.Raw.TryGetValue(InibinReader.KeyHash(key), out var value) && value.IsNumeric ? value.AsDouble() : 0.0;
        var overrideCast = Number("SpellData*OverrideCastTime");
        // The shipped script's CastTime global comes first (Jarvan IV: GameData.SpellScriptCastTime).
        var cast = _data.SpellScriptCastTime(name) ?? (overrideCast != 0.0 ? overrideCast : 0.5 * (1.0 + Number("SpellData*DelayCastOffsetPercent")));
        if (channel > 0.0) return info with { DesignerCastTime = (float)cast, DesignerTotalTime = (float)(cast + channel) };
        // The 1.0.0.150 records can hold the channel themselves. VarusQ's does (1.25), the one champion spell with it: Riot's answers for it are
        // 0.125 / 1.375 (863 of 863 in the 151/152 replays), ours went out as 0.125 / 0.5. Its hold is VarusQ.lua's own, not an engine channel.
        var recordChannel = Number("SpellData*ChannelDuration");
        if (recordChannel > 0.0) return info with { DesignerCastTime = (float)cast, DesignerTotalTime = (float)(cast + recordChannel) };
        // A total time shorter than the cast time is raised to it. The 150 records with a total below their cast time (no channel) are the four
        // Kha'Zix evolutions (OverrideCastTime 2.0, DelayTotalTimePercent -0.5: 2.0 / 1.0), ShacoBoxSpell (0.25 / 0.1) and XerathLocusOfPower
        // (0.75 / 0); Riot's 150/151 replays send them as 2.0 / 2.0 (7 of 7), 0.25 / 0.25 (1225 of 1225) and 0.75 / 0.75 (20 of 20). Our 1.0
        // ended the client's SpellCaster of an evolution halfway through its windup.
        return info with { DesignerCastTime = (float)cast, DesignerTotalTime = (float)Math.Max(cast, _data.DesignerTotalTime(spell)) };
    }

    /// <summary>
    /// Riot's 1.0.0.150/151 server listed the caster as the one target of a self-targeted spell's cast answer (TargettingType 0), at the
    /// launch position, hit result 0 (also a TargettingType 4 spell with AlwaysSelf, see HasAlwaysSelf): 1648 of the 1649 self-targeted cast answers of the three 1.0.0.150 replays, 24640 of 24684 with the 73
    /// 1.0.0.151 ones (Recall, potions, RengarQ, Pounce, PickACard, DianaOrbs, EliseR, Fiora's FioraDanceStrike child...); none had an empty
    /// list, the rest named another unit. Ours left the list empty. An attack (flags bit 0) keeps its own list.
    /// </summary>
    private SpellCastInfo WithSelfTarget150(Entity caster, SpellCastInfo info)
    {
        if (info.Targets.Count != 0 || (info.Flags & 0x01) != 0) return info;
        _spellNamesByHash ??= SpellNamesByHash();
        if (!_spellNamesByHash.TryGetValue(info.SpellHash, out var name)) return info;
        SpellData spell;
        try { spell = _data.Spell(name); }
        catch (InibinException) { return info; }
        var targeting = Bb.BbChampionModule.Targeting(spell);
        if (targeting != Amberline.Scripting.BuildingBlocks.Runtime.BbTargetType.TTYPE_Self &&
            !(targeting == Amberline.Scripting.BuildingBlocks.Runtime.BbTargetType.TTYPE_SelfAOE && HasAlwaysSelf(spell))) return info;
        return info with { Targets = [new SpellCastTarget(caster.NetId, info.LaunchPosition, 0)] };
    }

    private readonly System.Collections.Concurrent.ConcurrentDictionary<uint, uint> _spellNetIdsByMissile = new();

    /// <summary>
    /// 1.0.0.150 (20 December 2026): Riot's server gave every cast its own spell net id, allocated from the object ids right after the cast's
    /// missile id: 5 754 of the 6 601 cast answers of the three 150 replays carry missile id + 1, the other 847 carry 0 (attacks sent as
    /// spells, BbHookRouter.RunAttackCast); the missile replications (0x3A) carry the same id as the cast answer of their missile (123 of
    /// 123, and missile id + 1 for the 2 134 missiles with no answer). Ours wrote the caster's net id. The senders still fill the caster's id
    /// (or 0 for an attack); it is replaced here by an id taken from the missile range, one per cast and kept for its missile's packets.
    /// Riot also allocated a missile id for a cast with no missile (its answers carry one); ours keeps 0 there (Reconstruction: the client's
    /// use of a missile id that names no object is not read).
    /// </summary>
    private SpellCastInfo WithSpellNetId150(SpellCastInfo info, bool answer = false)
    {
        if (info.SpellNetId == 0 || info.SpellNetId != info.CasterNetId) return info;
        if (info.MissileNetId == 0) return info with { SpellNetId = _allocate(UnitType.Missile) };
        // A cast answer always takes a fresh id (a missile id handed out again after the range wrapped must not inherit an old cast's).
        var id = answer
            ? _spellNetIdsByMissile[info.MissileNetId] = _allocate(UnitType.Missile)
            : _spellNetIdsByMissile.GetOrAdd(info.MissileNetId, _ => _allocate(UnitType.Missile));
        return info with { SpellNetId = id };
    }

    // SpellData*Flags 0x40000 (AlwaysSelf). A self-centred area spell with it (TargettingType 4: RengarR, OlafRagnarok, NocturneShroudofDarkness,
    // Highlander, Meditate, Tremors2, RivenMartyr...) never had an empty list on Riot's server either: 7375 such answers in the 1.0.0.150/151
    // replays, none empty, the caster alone when no one else was listed (4834); without the flag 2794 of 7516 were empty (RengarW, Swipe...).
    private static bool HasAlwaysSelf(SpellData spell) =>
        spell.Raw.TryGetValue(Amberline.Data.InibinReader.KeyHash("SpellData*Flags"), out var flags) && (flags.AsClientInt() & 0x40000) != 0;

    // The cast packet's spell carries the Instacast bit (SpellData*Flags 4), the bit Client_DoCastSpell tests.
    private bool IsInstacast(SpellCastInfo info)
    {
        _spellNamesByHash ??= SpellNamesByHash();
        return _spellNamesByHash.TryGetValue(info.SpellHash, out var name) && _data.Spell(name).IsInstant;
    }

    // Riot's 1.0.0.150/151 server wrote 0 in the speed field of a circle missile's replication (CastType 4): every one of the 13 such
    // spells of the LoLReplay replays (AhriFoxFireMissile 1038 packets, DianaOrbsMissile 1506, DianaArcThrow and its Inner/Outer arcs
    // 3166), while the 353 missile and line-missile spells (CastType 1 and 3) carry the record's MissileSpeed. Ours wrote the length of
    // the launch velocity (300, 390, 1680).
    private bool IsCircleMissile(SpellCastInfo info)
    {
        _spellNamesByHash ??= SpellNamesByHash();
        if (!_spellNamesByHash.TryGetValue(info.SpellHash, out var name)) return false;
        try { return Bb.BbChampionModule.CastType(_data.Spell(name)) == 4; }
        catch (InibinException) { return false; }
    }

    private Dictionary<uint, string> SpellNamesByHash()
    {
        var names = new Dictionary<uint, string>();
        foreach (var name in _data.SpellInibinNames) names.TryAdd(SpellSystem.ProtocolHash(name), name);
        return names;
    }

    public void SendMissile(Entity caster, SpellCastInfo info, Position3 position,
        Position3 direction, Position3 velocity, Position3 startPoint, Position3 endPoint,
        Position3? unitPosition = null, Position3? casterPosition = null, bool needsCastAnnouncement = false)
    {
        info = WithSpellNetId150(info);
        info = WithDesignerTimes150(info);
        var speed = Math.Sqrt(velocity.X * velocity.X + velocity.Y * velocity.Y + velocity.Z * velocity.Z);
        var wireSpeed = IsCircleMissile(info) ? 0f : Float(speed);
        var wireCasterPosition = casterPosition ?? position;
        if (_queue is IReplicationIntentQueue typed)
        {
            typed.EnqueueMissile(new MissileReplicationMessage(
                caster.NetId, position, wireCasterPosition, direction, velocity,
                startPoint, endPoint, unitPosition ?? startPoint,
                wireSpeed, 0.0f, 0, info, NeedsCastAnnouncement: needsCastAnnouncement));
            return;
        }
        Enqueue(SpellPackets.MissileReplication(caster.NetId, position, wireCasterPosition,
            direction, velocity, startPoint, endPoint, unitPosition ?? startPoint,
            wireSpeed, 0.0f, 0, info));
    }

    public void RefreshMissile(Entity caster, SpellCastInfo info, Position3 position,
        Position3 direction, Position3 velocity, Position3 startPoint, Position3 endPoint,
        Position3 unitPosition, Position3 casterPosition, float speed, float lifePercentage)
    {
        info = WithSpellNetId150(info);
        info = WithDesignerTimes150(info);
        if (_queue is IReplicationIntentQueue typed)
        {
            typed.EnqueueMissile(new MissileReplicationMessage(
                caster.NetId, position, casterPosition, direction, velocity,
                startPoint, endPoint, unitPosition, IsCircleMissile(info) ? 0f : speed, lifePercentage, 0, info,
                RefreshOnly: true));
        }
    }

    public void SendChainMissileSync(Entity caster, uint missileNetId, IReadOnlyList<uint> targets, bool attack = false)
    {
        if (_queue is IReplicationIntentQueue typed)
            typed.EnqueueChainMissileSync(new ChainMissileSyncReplicationMessage(missileNetId, caster.NetId, targets.ToArray(), attack));
        else Enqueue(SpellPackets.ChainMissileSync(missileNetId, caster.NetId, targets));
    }

    public void SendLineMissileHitList(uint missileNetId, IReadOnlyList<uint> targets)
    {
        if (missileNetId == 0 || targets.Count == 0) return;
        if (_queue is IReplicationIntentQueue typed)
            typed.EnqueueLineMissileHitList(new LineMissileHitListReplicationMessage(missileNetId, targets.ToArray()));
        else Enqueue(SpellPackets.LineMissileHitList(missileNetId, targets));
    }

    public void RetireCastMissile(uint missileNetId)
    {
        if (_queue is IReplicationIntentQueue typed)
            typed.EnqueueEffectDestroy(new EffectDestroyReplicationMessage(
                SpellPackets.DestroyMissile(missileNetId), missileNetId, LateCopiesOnly: true));
    }

    public void SendMissileRetarget(uint missileNetId, Position3 end)
    {
        if (missileNetId != 0) Enqueue(SpellPackets.ChangeMissileTarget(missileNetId, 0, end));
    }

    public void SendDestroyMissile(uint missileNetId)
    {
        var packet = SpellPackets.DestroyMissile(missileNetId);
        if (_queue is IReplicationIntentQueue typed)
        {
            typed.EnqueueEffectDestroy(new EffectDestroyReplicationMessage(packet, missileNetId));
            return;
        }
        Enqueue(packet);
    }

    /// <summary>
    /// Every path and stop a unit is handed goes out as one <c>WaypointList</c>, pets, boxes and heroes alike. Retail re-sends
    /// the path of an AI unit whenever its script or native state asks for one: the shipped <c>Pet.luaobj</c> calls the state natives
    /// on each order (<c>OnOrder</c>) and on each acquisition or state change (<c>TimerFindEnemies</c>, <c>TimerScanDistance</c>),
    /// and each ask is one packet. A repeated stop is therefore sent, not deduplicated. Owner decision,
    /// 25 October 2026: retail even where it measures worse; batch 229 records the match numbers.
    /// <para>
    /// A walk of a non-hero unit ends that unit's attack on its clients first (batch 716). The stock client runs every non-hero unit
    /// (pet, clone, ghoul, Nimbus clone, lane minion, monster) as an obj_AI_Minion: from its 0x0D on, the unit's attack state starts
    /// the last attack again every attack period (UpdatePimpl) and every start erases the path the unit follows; only a
    /// 0x39 or the unit's own death ends that state, and neither a route nor a reveal does. A route sent into that state
    /// is walked until the next start at most, and then the unit swings in place at a target it no longer reaches while the server
    /// walks it and deals nothing (Tibbers chasing a target inside his 100-unit cancel band, which Pet.lua turns neither on nor off).
    /// The lane minions' and the monsters' own natives stop before they walk (MinionAiSystem.StopAttack, NeutralLuaAiEngine.CloseToTarget);
    /// every other route of a non-hero unit is published here. <see cref="CombatPackets.StopAttack"/> sends the stop only to a client
    /// still in that state, so a unit already stopped costs nothing. A one-point path is a stop, not a walk, and a hero has no such
    /// repeat (its stop also ends a channel), so neither gets one. Reconstruction: where retail's native sent its stop is unrecovered;
    /// The client shows it must precede the walk.
    /// </para>
    /// </summary>
    public void SendWaypoints(Entity unit, IReadOnlyList<Position2> points, long syncId)
    {
        // Patch 150: a stop to walk (0x02, CombatPackets.StopAttack).
        // A hero that walks away from the fight (a move order dropped its target) gets the stop after the hit (0x03) instead, as Riot's
        // (HeroSwingStillPlaying).
        if (points.Count > 1 && unit.ClientAttackArmed &&
            (unit.UnitType != UnitType.Hero || HeroSwingStillPlaying(unit)) &&
            CombatPackets.StopAttack(unit, moving: unit.UnitType != UnitType.Hero || unit.AttackTarget is not null) is { } stop)
            Enqueue(stop);
        Enqueue(VisionPackets.WaypointList(unit.NetId, points, checked((uint)syncId)));
    }

    /// <summary>
    /// Patch 150: a hero's route that starts while its last swing is still the client's attack (the swing's period runs, no cast took its
    /// place) is preceded by the stop to walk, as for the other units. Riot's 1.0.0.150 server did so: in the spectator replay 97b41d48
    /// no hero route followed a hero attack without a 0x33 first (1 691 stops, the route 0-2 frames later), in the 151 streams 74 of
    /// about 16 500; every one of those stops came within 2 s of the attack, none later (the 0x02 in 939 of them, 0x03, or 0x11/0x10 for
    /// a cut windup); in a chase (attack, walk, attack the same hero) the stop is mostly the 0x02 (953 of 1 303 in the four 150 replays),
    /// while over all the attacks that end a sequence it is mostly the 0x03 (6 729 against 573 0x02 in the same replays): the 0x02 is the
    /// stop of a hero that walks after the target it keeps, the 0x03 the one of a hero that leaves it (a move order drops the target).
    /// Without it the client kept the hero in its attack state while it walked. A
    /// hero is skipped while a channel, a forced move or a cast holds it: the stop ends the client's current SpellCaster, whatever it is
    /// (CombatPackets.StopAttack).
    /// </summary>
    private static bool HeroSwingStillPlaying(Entity hero) =>
        (hero.ClientSwingDropped || hero.ClientSwingMissileNetId != 0 && hero.AttackCooldown > 0.0) &&
        hero.ActiveScriptChannels == 0 && hero.ForcedMove is null && hero.PendingCast is null;

    // Whether a unit gets a stop-attack (0x39) and with which flags is CombatPackets.StopAttack's decision, the same one the minion
    // AI, the neutral wire and the session detach use: a swing the server dropped is not played, a hit that stands keeps its shot.
    public void SendStopAttack(Entity unit)
    {
        if (CombatPackets.StopAttack(unit) is { } packet) Enqueue(packet);
    }

    public void SendForcedStop(Entity unit)
    {
        if (CombatPackets.StopAttack(unit, forceStop: true) is { } packet) Enqueue(packet);
    }

    public void SendLostTargetStop(Entity unit, bool atCastFrame) => Enqueue(CombatPackets.LostTargetStop(unit, atCastFrame));

    public void SendFinishCast(Entity unit) => Enqueue(SpellPackets.FinishCast(unit.NetId));

    public void SendCooldown(Entity unit, int slot, double seconds, bool summoner = false) =>
        Enqueue(SpellPackets.SetCooldown(unit.NetId, checked((byte)slot), Float(seconds), summoner));

    // The ready-voice bit (Patch150Wire.SetCooldown) in 74 of Riot's 1.0.0.151 replays: never on a time the script writes as a literal (the 0,
    // 0.5 and 1 s lockouts of a second cast: Ahri, Irelia, Jarvan IV, Riven, Talon, Twisted Fate, Wukong, 400 packets), and on a computed one
    // for every champion but these, whose replays never have it (Nidalee 1178 packets, Xin Zhao 803, Elise 751, Kha'Zix 252, Jayce 235...).
    private static readonly HashSet<string> NoReadyVoice = new(StringComparer.OrdinalIgnoreCase)
    {
        "Annie", "Draven", "Elise", "Jayce", "Karma", "Khazix", "Leblanc", "Maokai", "Mordekaiser", "Nidalee", "Shaco", "XinZhao", "Yorick",
    };

    public void SendScriptCooldown(Entity unit, int slot, double seconds, bool computed) =>
        Enqueue(SpellPackets.SetCooldown(unit.NetId, checked((byte)slot), Float(seconds),
            readyVoice: slot == 3 && computed && !NoReadyVoice.Contains(unit.ChampionName ?? "")));

    // Temporary life can expire in the same step as ordinary respawn. Both
    // must retain lifecycle order (both are lifecycle packets; Flush keeps their queue order).
    // Batch 833: the duration is read now, not in the deferred builder: a respawn in the same step has cleared RespawnAt by the flush.
    public void SendForceDead(Entity unit, double deathDuration)
    {
        var duration = Float(deathDuration);
        _queue.EnqueueLifecycle(unit.NetId, 0, _ => CombatPackets.ForceDead(unit.NetId, duration));
    }

    public void SendSay(Entity unit, string text, int floatTextType) =>
        Enqueue(CombatPackets.MessageToClient(unit.NetId, text, floatTextType));

    public void SendShowHealthBar(Entity unit, bool show) =>
        Enqueue(CombatPackets.ShowHealthBar(unit.NetId, show));

    public void SendUpgrade(Entity unit, int slot, int rank, int pointsLeft) =>
        Enqueue(SpellPackets.UpgradeSpellAnswer(unit.NetId, checked((byte)slot),
            checked((byte)rank), checked((byte)pointsLeft)));

    public void SendFaceDirection(Entity unit, Position3 direction) =>
        Enqueue(SpellPackets.FaceDirection(unit.NetId, direction));

    public void SendFaceDirection(Entity unit, Position3 direction, bool doLerp, float lerpTime) =>
        Enqueue(SpellPackets.FaceDirection(unit.NetId, direction, doLerp, lerpTime));

    public void PlayAnimation(Entity unit, string name, bool loop = false, bool lockAnimation = false,
        bool blend = true, float duration = 0, uint extraFlags = 0)
    {
        unit.AnimationSerial++;
        // A play the client refuses while locked leaves the lock as it was; an accepted one with the lock bit sets it.
        unit.AnimationLocked |= lockAnimation;
        Enqueue(SpellPackets.PlayAnimation(unit.NetId, name, loop, lockAnimation, blend, duration, extraFlags));
    }

    public void PlayEmote(Entity unit, ChampionEmote emote) =>
        Enqueue(EmotePackets.Play(unit.NetId, emote));

    public void StopAnimation(Entity unit, bool blend = true, string name = "")
    {
        unit.AnimationSerial++;
        unit.AnimationLocked = false;
        Enqueue(SpellPackets.StopAnimation(unit.NetId, blend, name));
    }

    public void SetAnimationStates(Entity unit, IReadOnlyList<(string Original, string Replacement)> states) =>
        Enqueue(SpellPackets.SetAnimationStates(unit.NetId, states));

    public void SetAutoAttackSpellSlot(Entity unit, int slot) =>
        Enqueue(SpellPackets.SetAutoAttackSpellSlot(unit.NetId, slot, slot < 0 ? null : unit.CritAttackOverride150?.Slot));

    public void SendDash(Entity unit, Position2 start, Position2 destination,
        double speed, double gravity, long syncId, uint followNetId = 0,
        double followDistance = 0.0, double followBackDistance = 0.0, bool keepFacing = false, double pathLead = 0.0)
    {
        if (unit.ForcedMove is { Completed: false } move &&
            (move.Destination == destination ||
             move.FirstCollision && start == unit.Position && speed == move.Speed))
        {
            move.DashPresentation = true;
            move.DashGravity = gravity;
            move.DashFollowDistance = followDistance;
            move.DashFollowBackDistance = followBackDistance;
            move.AnnouncedEnd = followNetId == 0 ? destination : null;
            DashFacing150.Set(move, keepFacing);
        }
        Enqueue(VisionPackets.Dash(unit.NetId, start, destination, checked((float)speed),
            _bounds, checked((uint)syncId), followNetId, checked((float)followDistance),
            checked((float)gravity), checked((float)followBackDistance), keepFacing, pathLead));
    }

    public void SendPushCharacterData(Entity unit, uint changeId, string skinName, bool useSpells = false) =>
        SendCharacterData(new(unit.NetId, changeId, skinName, useSpells));

    public void SendPopCharacterData(Entity unit, uint changeId) =>
        SendCharacterData(new(unit.NetId, changeId, null));

    public void SendPopAllCharacterData(Entity unit) =>
        SendCharacterData(CharacterDataReplicationMessage.PopAll(unit.NetId));

    private void SendCharacterData(CharacterDataReplicationMessage message)
    {
        if (_queue is IReplicationIntentQueue typed) typed.EnqueueCharacterData(message);
        else Enqueue(message.Packet);
    }

    public void SendProjectedMissile(MissileCasterProjection projection, SpellCastInfo info,
        Position3 position, Position3 direction, Position3 velocity,
        Position3 startPoint, Position3 endPoint, Position3 unitPosition,
        Position3 casterPosition)
    {
        info = WithSpellNetId150(info);
        info = WithDesignerTimes150(info);
        var speed = Math.Sqrt(velocity.X * velocity.X + velocity.Y * velocity.Y + velocity.Z * velocity.Z);
        if (_queue is IReplicationIntentQueue typed)
            typed.EnqueueMissile(new MissileReplicationMessage(projection.NetId,
                position, casterPosition, direction, velocity, startPoint, endPoint,
                unitPosition, Float(speed), 0.0f, 0, info,
                CasterProjection: projection));
        else
        {
            // Direct capture sinks have no observer views. Retain the native
            // creation-before-reference order rather than emitting a helper
            // ID that the capture's client could not resolve.
            foreach (var packet in TemporaryCasterPackets.Create(projection, info, _syncIds.Next))
                Enqueue(packet);
            Enqueue(SpellPackets.MissileReplication(projection.NetId,
                position, casterPosition, direction, velocity, startPoint, endPoint,
                unitPosition, Float(speed), 0.0f, 0, info));
        }
    }

    public void RefreshProjectedMissile(MissileCasterProjection projection, SpellCastInfo info,
        Position3 position, Position3 direction, Position3 velocity,
        Position3 startPoint, Position3 endPoint, Position3 unitPosition,
        Position3 casterPosition, float speed, float lifePercentage)
    {
        info = WithSpellNetId150(info);
        info = WithDesignerTimes150(info);
        if (_queue is IReplicationIntentQueue typed)
            typed.EnqueueMissile(new MissileReplicationMessage(projection.NetId,
                position, casterPosition, direction, velocity, startPoint, endPoint,
                unitPosition, speed, lifePercentage, 0, info,
                RefreshOnly: true, CasterProjection: projection));
    }

    /// <summary>
    /// 1.0.0.150: the NpcDie (0x9B) of an AI script's <c>Die(unit, source)</c> on a unit that does not die (invulnerable). Riot's server
    /// sent it anyway: Pix (LuluFairyAI) got one every update while Lulu was dead, killer 0, @9 0, @10 the damage source (1,
    /// DAMAGESOURCE_INTERNALRAW), duration 0 (3 159 packets in 5 games of the 1.0.0.150/151 replays), and stayed alive.
    /// </summary>
    public void SendScriptDie(Entity unit, double damageSource)
    {
        if (!IsReferenceReady(unit)) return;
        Enqueue(CombatPackets.NpcDie(unit.NetId, 0, deathDuration: 0f, damageType: (byte)damageSource, noKiller: true));
    }

    public void RetireProjectedCaster(uint casterNetId)
    {
        if (_queue is IReplicationIntentQueue typed)
            typed.EnqueueTemporaryCasterRetirement(new TemporaryCasterRetirementMessage(casterNetId));
        else
            _queue.Enqueue(CombatPackets.NpcDie(casterNetId, casterNetId), global: true);
    }

    public void SendSpellData(Entity unit, string spellName, int slot)
    {
        while (unit.ActiveSpellNames.Count <= slot) unit.ActiveSpellNames.Add(string.Empty);
        unit.ActiveSpellNames[slot] = spellName;
        // BBSetSpell uses 0x35: 0x73 resets the native rank to one on a name change.
        Enqueue(SpellPackets.ChangeSlotSpellName(unit.NetId,
            checked((byte)slot), spellName, isSummoner: false));
    }

    public void SendSetSpellData(Entity unit, uint spellHash, int slot) =>
        Enqueue(SpellPackets.SetSpellData(unit.NetId, spellHash, checked((byte)slot)));

    public void SendSpellName(Entity unit, string spellName, int slot, bool summoner = true) =>
        Enqueue(SpellPackets.ChangeSlotSpellName(unit.NetId, checked((byte)slot),
            spellName, summoner));

    public void SendSpellTargetingType(Entity unit, int slot, byte targetingType,
        bool summoner = false) =>
        Enqueue(SpellPackets.ChangeSlotSpellType(unit.NetId, checked((byte)slot),
            targetingType, summoner));

    public void SendSpellOffsetTarget(Entity unit, int slot, uint targetNetId) =>
        Enqueue(SpellPackets.SpellOffsetTarget(unit.NetId, checked((byte)slot), targetNetId));

    public void SendSlotSpellIcon(Entity unit, int slot, byte iconIndex, bool summoner) =>
        Enqueue(SpellPackets.ChangeSlotSpellIcon(unit.NetId, checked((byte)slot), iconIndex, summoner));

    public void SendCharacterFade(Entity unit, short fadeId, float? amount = null,
        float duration = 0.0f) =>
        Enqueue(SpellPackets.CharacterFade(unit.NetId, fadeId, amount, duration));

    public void SendTeleport(Entity unit, Position2 destination, byte teleportId,
        long syncId, Position2? staging)
    {
        Enqueue(VisionPackets.Teleport(unit.NetId, destination, teleportId, _bounds,
            checked((int)syncId), staging));
    }

    public void SendCamera(Entity unit, Position2 position) =>
        // Batch 460: the ground height under the point, the Y of the position variable the script passes (BBGetUnitPosition, BBSetCameraPosition).
        Enqueue(VisionPackets.SetCameraPosition(unit.NetId, new Position3(position.X, _height(position.X, position.Z), position.Z)));

    public void SendSpawn(Entity unit)
    {
        SendMinionSpawn(unit, unit.Name, unit.Name, unit.IsWard);
    }

    public void SendMinionSpawn(Entity unit, string displayName, string skinName,
        bool ignoreCollision = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(skinName);
        var team = TeamMapping.ToNative(unit.Team);
        Enqueue(SpawnPackets.SpawnMinion(new SpawnMinionSnapshot(
            unit.NetId, checked((byte)unit.NodeId), unit.Position, team,
            displayName, skinName, unit.IsWard, ignoreCollision, unit.SkinId, (float)unit.VisibilitySize), _height));
    }

    public void SendInitialVisibility(Entity unit, Position2? wirePosition = null)
    {
        Enqueue(VisionPackets.EnterVisibilityClient(unit.NetId, unit.Name, 0,
            Float(unit.MaxHealth), Float(unit.Health), wirePosition ?? unit.Position,
            unit.Facing));
        Enqueue(VisionPackets.EnterLocalVisibility(unit.NetId,
            Float(unit.MaxHealth), Float(unit.Health)));
    }

    public void SendNidaleeTrap(Entity trap, Team ownerTeam)
    {
        ArgumentNullException.ThrowIfNull(trap);
        if (trap.Kind != EntityKind.NidaleeTrap)
            throw new ArgumentException("Nidalee trap replication requires a trap entity.", nameof(trap));
        // Production delivery rebuilds registered traps per observer and
        // assigns their replication counters during the reveal. A second
        // queued template would arrive afterward with stale stat counters.
        // Plain packet replay has no visibility refresh and still needs it.
        if (_queue is IReplicationIntentQueue) return;
        var team = TeamMapping.ToNative(ownerTeam);
        Enqueue(SpawnPackets.SpawnMinion(new SpawnMinionSnapshot(
            trap.NetId, 0x40, trap.Position, team,
            "Noxious Trap", "Nidalee_Spear", IgnoreCollision: true, Targetable: false, TargetableToTeam: CombatPackets.SFlagNontargetableAll), _height));
        Enqueue(CombatPackets.MinionStats(trap.NetId, new MinionStatsSnapshot(
            Hp: 1.0f, AttackDamage: 0.0f, Speed: 0.0f, Armor: 0.0f,
            SpellBlock: 0.0f, AttackSpeedMod: 1.0f,
            ActionState: trap.NoRender ? CharacterState.NoRenderBit : 0u,
            MagicImmune: 1, Invulnerable: 1), _syncIds.Next(trap.NetId)));
        // Serialize Bushwhack's additive -1 modifier before native visibility entry.
        Enqueue(CombatPackets.MinionVisionPercentModifier(trap.NetId, -1.0f,
            _syncIds.Next(trap.NetId)));
        Enqueue(VisionPackets.EnterVisibilityClient(trap.NetId, "Nidalee_Spear", 0,
            maxHealth: 1.0f, health: 1.0f,
            position: trap.Position, facing: trap.Facing));
        Enqueue(VisionPackets.EnterLocalVisibility(trap.NetId, 1.0f, 1.0f));
        // The setup animation is Bushwhack's own BBPlayAnimation (the script plays it once); the template does not repeat it.
    }

    public void SendNidaleeTrapDeath(uint trapNetId) =>
        // Preserve effect teardown before native object death. Global routing
        // reaches known traps in fog while still requiring both object references.
        _queue.Enqueue(CombatPackets.NpcDie(trapNetId, trapNetId), global: true);

    public void SendOriannaBall(OriannaBallReplication snapshot, bool teleport, byte teleportId)
    {
        var managedProjection = _updateBall is not null;
        if (_updateBall is not null)
            _updateBall(snapshot, teleport);

        if (teleport)
        {
            Enqueue(VisionPackets.Teleport(snapshot.NetId, snapshot.Position, teleportId,
                _bounds, syncId: 1));
        }
        else if (!managedProjection)
        {
            Enqueue(SpawnPackets.SpawnMinion(new SpawnMinionSnapshot(
                snapshot.NetId, 0x40, snapshot.Position, snapshot.Team,
                "TheDoomBall", "OriannaBall", IgnoreCollision: true, SkinId: snapshot.SkinId, Targetable: false, TargetableToTeam: CombatPackets.SFlagNontargetableAll), _height));
            Enqueue(CombatPackets.MinionStats(snapshot.NetId, new MinionStatsSnapshot(
                snapshot.Hp, snapshot.AttackDamage, snapshot.Speed, snapshot.Armor,
                snapshot.SpellBlock, AttackSpeedMod: 1.0f,
                ActionState: CharacterState.GhostedBit | CharacterState.ForceRenderParticlesBit,
                MagicImmune: 1, Invulnerable: 1), _syncIds.Next(snapshot.NetId)));
        }
        if (managedProjection)
        {
            // ReplicationDelivery rebuilds the creation/visibility burst for
            // each observer. Keep the authoritative action-time stat update
            // and movement order in the queue; C2/B5/26 are reconstructed by
            // that flush and must not be emitted directly here.
            Enqueue(CombatPackets.MinionStats(snapshot.NetId,
                new MinionStatsSnapshot(snapshot.Hp, snapshot.AttackDamage,
                    snapshot.Speed, snapshot.Armor, snapshot.SpellBlock,
                    AttackSpeedMod: 1.0f,
                    ActionState: CharacterState.GhostedBit | CharacterState.ForceRenderParticlesBit |
                        (_isBallNoRender?.Invoke(snapshot.NetId) == true
                        ? CharacterState.NoRenderBit : 0u),
                    MagicImmune: 1, Invulnerable: 1),
                _syncIds.Next(snapshot.NetId)));
        }
        Enqueue(VisionPackets.WaypointList(snapshot.NetId, [snapshot.Position], syncId: 1));
        if (!managedProjection)
        {
            Enqueue(VisionPackets.EnterVisibilityClient(snapshot.NetId, "OriannaBall", 0,
                maxHealth: 0.0f, health: 0.0f,
                position: new Position2(snapshot.Position.X, _height(snapshot.Position.X, snapshot.Position.Z)),
                facing: new Position2(0.0, 1.0)));
            Enqueue(VisionPackets.EnterLocalVisibility(snapshot.NetId, 0.0f, 0.0f));
            Enqueue(SpawnPackets.AddPerceptionBubble(new PerceptionBubble(
                BubbleType: 0,
                Position: new Position3(snapshot.Position.X,
                    _height(snapshot.Position.X, snapshot.Position.Z), snapshot.Position.Z),
                Radius: 225.0f,
                Ttl: 25000.0f,
                BubbleId: snapshot.NetId,
                ClientNetId: 0)));
        }
    }

    public void RemoveOriannaBall(uint objectNetId)
    {
        if (_removeBall is not null)
        {
            _removeBall(objectNetId);
            return;
        }
        Enqueue(VisionPackets.LeaveVisibility(objectNetId)[0]);
        Enqueue(VisionPackets.LeaveLocalVisibility(objectNetId));
        Enqueue(SpawnPackets.RemovePerceptionBubble(objectNetId));
    }

    public void SendPetSpawn(Entity unit, SpawnPetSnapshot snapshot)
    {
        if (snapshot.NetId != unit.NetId || snapshot.OwnerNetId != unit.OwnerNetId)
            throw new ArgumentException("Pet snapshot does not describe the supplied entity", nameof(snapshot));
        Enqueue(SpawnPackets.SpawnPet(snapshot, _height));
    }

    public void SendStats(Entity unit)
    {
        _sendStats(unit);
    }

    public void SendCombatState(Entity unit) => _sendCombatState(unit);

    public void SendAttackSpeed(Entity unit)
    {
        if (unit.UnitType is UnitType.Hero or UnitType.Turret)
            _sendStats(unit);
        else
            Enqueue(CombatPackets.MinionAttackSpeed(unit.NetId, Float(unit.AttackSpeedMod),
                _syncIds.Next(unit.NetId)));
    }

    public void SendMovementSpeed(Entity unit)
    {
        if (unit.UnitType is not (UnitType.Minion or UnitType.Monster) ||
            !IsReferenceReady(unit)) return;
        Enqueue(CombatPackets.MinionMovementSpeed(unit.NetId, Float(unit.Speed),
            _syncIds.Next(unit.NetId)));
    }

    public void SendHealth(Entity unit, double health)
    {
        Enqueue(CombatPackets.ReplicationHp(unit.NetId, Float(health),
            syncId: _syncIds.Next(unit.NetId),
            isHero: unit.UnitType == UnitType.Hero,
            isTurret: unit.IsSceneTurret));
    }

    private readonly System.Collections.Concurrent.ConcurrentDictionary<uint, uint> _packages = new();

    /// <inheritdoc />
    public uint EffectPackage { get; set; }

    /// <summary>The 150 package key recorded for an effect by its net id, 0 for none (Patch150Units.FxPackageOfEffect).</summary>
    public uint PackageOf(uint effectNetId) => _packages.TryGetValue(effectNetId, out var key) ? key : 0;

    private readonly System.Collections.Concurrent.ConcurrentDictionary<uint, uint> _fourths = new();

    // 1.0.0.150 (20 December 2026): the unit an effect was bound to, for the header of its FXKill. Riot's 150 server put the bound unit in
    // the kill's header: 4 519 of the 5 503 kills of a bound effect in the three 150 replays (Landslide_buf, armsmaster_empower_buf,
    // Elise_spider_Q_tar, TeleportHome...), 0 for every kill of an unbound effect (719). Unexplained: the other 984 bound kills carried 0
    // (vayne_W_ring1/2, galio_windTunnel_speed_buf, olaf_waterLog_debuf and taricgemstorm always did); neither the creation's flags, package,
    // fourth id nor a buff removal in the same frame separates them. Ours always wrote 0.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<uint, uint> _binds = new();

    private readonly System.Collections.Concurrent.ConcurrentDictionary<ulong, uint> _buffPackages = new();

    /// <summary>
    /// The 150 package key of the last buff add sent for this holder's slot, 0 for none (Patch150Units.BuffPackageOfAdd). Riot's 150 server
    /// fills it on every BuffAdd2: of the 15 642 adds in the 1.0.0.150 replays none carries 0; 7 446 name the caster's character and skin
    /// ([Character]MissFortune00 on MissFortunePassiveStack), the others an item ([Item]3022), [Shared] or a monster's character.
    /// </summary>
    public uint BuffPackageOf(uint holderNetId, byte slot) => _buffPackages.TryGetValue(((ulong)holderNetId << 8) | slot, out var key) ? key : 0;

    /// <inheritdoc />
    public uint EffectFourthNetId { get; set; }

    /// <inheritdoc />
    public double EffectHeightAboveGround { get; set; }

    /// <inheritdoc/>
    public bool EffectTargetAtOrigin { get; set; }

    /// <summary>The 150 fourth net id recorded for an effect, 0 for none (Patch150Units.FxFourthOfEffect).</summary>
    public uint FourthOf(uint effectNetId) => _fourths.TryGetValue(effectNetId, out var unit) ? unit : 0;

    public uint CreateEffect(string effectName, Position2 position, Position2? target = null,
        uint targetNetId = 0, uint bindNetId = 0, Position3 direction = default,
        Position2? ownerPosition = null, Team? alliedTeam = null, string? enemyEffectName = null,
        string? boneName = null, bool persistent = false, uint ownerHeroNetId = 0,
        Func<(Position2 Source, Position2 Target)>? livePositions = null,
        ushort flags = 0, string? targetBoneName = null, UnboundEffectFallback? unbound = null, Team? fowTeam = null, double fowRadius = 0.0) =>
        CreateEffectAt(effectName, position, target, targetNetId, bindNetId, direction, ownerPosition, alliedTeam, enemyEffectName, boneName,
            persistent, ownerHeroNetId, livePositions, flags, targetBoneName, unbound, fowTeam,
            EffectHeightAboveGround is var lift && lift != 0.0 && double.IsFinite(lift) ? (x, z) => _height(x, z) + lift : _height, fowRadius);

    /// <summary>
    /// Batch 582: the default hit pass's effect as the stock client draws a hit effect itself (the cast routine, for an
    /// attack: the effect routine with flags 8, the unit as bind, no bone, no target, at the point). Flag 8 skips the attachment to the bind
    /// unit, so the emitter keeps the world's orientation where it is put; the client reads the packet's height as is
    /// (it takes the float between the two grid shorts).
    /// </summary>
    public uint CreateHitEffect(string effectName, Position2 position, uint bindNetId, double height) =>
        CreateEffectAt(effectName, position, bindNetId: bindNetId, flags: 0x08, heightProvider: (x, z) => _height(x, z) + height);

    /// <summary>
    /// 1.0.0.150: the particles of the shared Taunt buff (DATA/Spells/Taunt.luaobj, which picks one by the taunter's mark), drawn natively
    /// (BbNativeHandlers.DrawTauntEffects). Riot's server sent them under the [Shared] package with flags 0x20 (EFFCREATE_SIMULATE_WHILE_OFF_SCREEN),
    /// as a script's effects: replays 150 (26 galio_taunt_unit_indicator) and 151 (62 of it, 100 Global_Taunt_multi_unit, 35 Global_Taunt,
    /// 86 shen_shadowDash_unit_impact), none under another key. Without it they went out under key 0 with flags 0.
    /// </summary>
    private static readonly HashSet<string> TauntParticles150 = new(StringComparer.OrdinalIgnoreCase)
    {
        "galio_taunt_unit_indicator", "Global_Taunt_multi_unit", "global_taunt", "shen_shadowDash_unit_impact",
    };

    private uint CreateEffectAt(string effectName, Position2 position, Position2? target = null,
        uint targetNetId = 0, uint bindNetId = 0, Position3 direction = default,
        Position2? ownerPosition = null, Team? alliedTeam = null, string? enemyEffectName = null,
        string? boneName = null, bool persistent = false, uint ownerHeroNetId = 0,
        Func<(Position2 Source, Position2 Target)>? livePositions = null,
        ushort flags = 0, string? targetBoneName = null, UnboundEffectFallback? unbound = null, Team? fowTeam = null,
        Func<double, double, double>? heightProvider = null, double fowRadius = 0.0)
    {
        var height = heightProvider ?? _height;
        ArgumentException.ThrowIfNullOrWhiteSpace(effectName);
        if (enemyEffectName is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(enemyEffectName);
            if (alliedTeam is null) throw new ArgumentException("An enemy effect variant requires its allied team.", nameof(alliedTeam));
        }
        var effect = _allocate(UnitType.Missile);
        if (EffectPackage != 0) _packages[effect] = EffectPackage;
        else if (TauntParticles150.Contains(GameData.ParticleStem(effectName)))
        {
            _packages[effect] = Amberline.Network.Protocol.Patch150Wire.PackageHash("[Shared]");
            flags |= 0x20;
        }
        if (EffectFourthNetId != 0) _fourths[effect] = EffectFourthNetId;
        if (bindNetId != 0) _binds[effect] = bindNetId;
        // A spell's hit effect (BbHookRouter.DrawDefaultEffect) goes out at the origin with height 0, as Riot's 150 server sent it.
        var atOrigin = EffectFourthNetId != 0 && position.Equals(default(Position2));
        // Native 0x8C uses its third position to refresh targetNetId. Keep an
        // explicit ownerPosition, and leave unbound effects' legacy field alone.
        var targetObjectPosition = ownerPosition ??
            (targetNetId != 0 ? target : null) ?? position;
        var targetAtOrigin = EffectTargetAtOrigin;
        var packet = CreatePacket(effectName, position, target, targetObjectPosition);
        if (_queue is IReplicationIntentQueue typed)
        {
            // Only the moving source/target coordinates vary on replay; effect
            // identity, object references, name and routing stay captured here.
            Func<bool, PlaintextPacket>? livePacket = livePositions is null ? null : enemy =>
            {
                var (source, currentTarget) = livePositions();
                return CreatePacket(enemy ? enemyEffectName ?? effectName : effectName,
                    source, currentTarget, currentTarget);
            };
            // Batch 419 (Reconstruction): the unbound variant of a bound effect, for the delivery to send when the bound unit is dead on the wire.
            PlaintextPacket? unboundPacket = null, unboundEnemyPacket = null;
            if (bindNetId != 0 && unbound is { } fallback)
            {
                unboundPacket = UnboundPacket(effectName, fallback);
                if (enemyEffectName is not null) unboundEnemyPacket = UnboundPacket(enemyEffectName, fallback);
            }
            typed.EnqueueEffectCreate(new EffectCreateReplicationMessage(packet, effect, position,
                alliedTeam, enemyEffectName is null ? null : CreatePacket(enemyEffectName,
                    position, target, targetObjectPosition),
                persistent, ownerHeroNetId, livePacket, BindNetId: bindNetId,
                UnboundPacket: unboundPacket, UnboundEnemyPacket: unboundEnemyPacket, FowTeam: fowTeam, FowRadius: fowRadius,
                ShownSeconds: persistent ? ShownSeconds(effectName, enemyEffectName) : null));
            return effect;
        }
        Enqueue(packet);
        return effect;

        PlaintextPacket UnboundPacket(string name, UnboundEffectFallback fallback)
        {
            // The placemarker rule (BbNativeHandlers.SpellEffectCreate): the unit's own point, no bind, and a unit target only when it is not the bound
            // unit. Reconstruction: the wire of an unbound effect is the placemarker's (batch 397-398), not a retail capture.
            var anchor = fallback.OwnerPosition ?? (fallback.TargetNetId != 0 ? fallback.Target : null) ?? fallback.Position;
            return FxPackets.CreateGroup(SpellPackets.BuffNameHash(GameData.ParticleStem(name)), effect,
                position: fallback.Position, bounds: _bounds, heightProvider: height,
                targetPosition: fallback.Target, ownerPosition: anchor,
                targetNetId: fallback.TargetNetId, bindNetId: 0, flags: flags,
                direction: direction,
                boneHash: boneName is null ? 0 : SpellPackets.BuffNameHash(boneName),
                targetBoneHash: targetBoneName is null ? 0 : SpellPackets.BuffNameHash(targetBoneName));
        }

        PlaintextPacket CreatePacket(string name, Position2 source,
            Position2? targetPoint, Position2 targetAnchor)
        {
            // Native particle lookups use the asset's stem (GameData.ParticleStem): the name without its extension, and without the spaces a
            // script leaves after it (StaticField's shipped script uses .prt instead of .troy; RivenFeint's E pads its name with two spaces).
            // Reconstruction: retail's hash of a padded or mistyped name is not recovered; the client's particle map is keyed by stem, so the
            // stem is the name the create can resolve to.
            var hashName = GameData.ParticleStem(name);
            return FxPackets.CreateGroup(SpellPackets.BuffNameHash(hashName), effect,
                position: source, bounds: _bounds, heightProvider: atOrigin ? static (_, _) => 0f
                    : targetAtOrigin ? (x, z) => x == 0.0 && z == 0.0 ? 0.0 : height(x, z) : height,
                targetPosition: targetAtOrigin ? default(Position2) : targetPoint, ownerPosition: targetAnchor,
                targetNetId: targetNetId, bindNetId: bindNetId, flags: flags,
                direction: direction,
                boneHash: boneName is null ? 0 : SpellPackets.BuffNameHash(boneName),
                targetBoneHash: targetBoneName is null ? 0 : SpellPackets.BuffNameHash(targetBoneName));
        }
    }

    public void KillEffect(uint effectNetId)
    {
        if (effectNetId == 0) return;
        _packages.TryRemove(effectNetId, out _);
        _fourths.TryRemove(effectNetId, out _);
        _binds.TryRemove(effectNetId, out var bound);
        var packet = FxPackets.Kill(effectNetId, bound);
        if (_queue is IReplicationIntentQueue typed)
        {
            typed.EnqueueEffectDestroy(new EffectDestroyReplicationMessage(packet, effectNetId));
            return;
        }
        Enqueue(packet);
    }

    public void RetireEffect(uint effectNetId)
    {
        if (effectNetId != 0 && _queue is IReplicationIntentQueue typed)
        {
            _binds.TryRemove(effectNetId, out var bound);
            typed.EnqueueEffectDestroy(new EffectDestroyReplicationMessage(FxPackets.Kill(effectNetId, bound), effectNetId, LateCopiesOnly: true));
        }
    }

    // Batch 947: the seconds by which an endless system of single particles has shown everything (both variants'), null when either keeps showing.
    private double? ShownSeconds(string effectName, string? enemyEffectName) =>
        _data.SingleParticleSeconds(effectName) is { } own
            ? enemyEffectName is null ? own : _data.SingleParticleSeconds(enemyEffectName) is { } theirs ? Math.Max(own, theirs) : null
            : null;

    /// <summary>
    /// Whether a buff of this name may appear on a client's wire at all. Unknown names make the stock client dump its
    /// entire buff hash map and assert, and a server-only marker (<see cref="BuffPayload.ServerOnlyMarker"/>) would be
    /// loaded as the buff script its name hash resolves to and drawn from that script's template: one ward placement
    /// painted Morgana's Q's DarkBinding_tar.troy on the ward that way (batch 157 part 2). Both kinds still apply
    /// their authoritative stats server-side; they simply send no add, renewal, removal or tooltip for themselves.
    /// </summary>
    /// <para>
    /// 1.0.0.150 (20 December 2026): an <c>BUFF_Internal</c> buff never reaches the client either. Riot's server sent none: of the
    /// 276 385 buff adds (0xB4) in the 1.0.0.150/151 replays (150/replays, 77 games), not one carries type 0, while every other
    /// type from 1 to 28 is there (Stun 5, Slow 10, Snare 11...). Internal markers such as UnlockAnimation, ExpirationTimer,
    /// AkaliSmokeBombInternal or Blitzcrank's self-Root during Rocket Grab only exist on the server.
    /// </para>
    private bool ReachesClient(BuffState buff) =>
        !buff.Payload.ServerOnlyMarker && buff.Type != BuffType.Internal && _data.ClientKnowsBuff(buff.Name);

    /// <summary>
    /// The duration every wire packet for <paramref name="buff"/> carries: the server's own remaining time, as the script set it.
    /// 1.0.0.150 (20 December 2026): Riot's server sent the script's duration exactly, with no margin for a periodically re-added buff
    /// (replays 150/151: SonaHymnofValorAuraB 0.25, AegisoftheLegionAuraFriend and WillOfTheAncientsFriendly 1.0, HeightenedLearning 5.0;
    /// we sent 0.283, 1.033 and 5.25). Where the client's copy runs out before the re-add, Riot sends the remove and a fresh add in the same
    /// frame (ReplicationDelivery.LapsedCopyRemove); <see cref="BuffPayload.WireDurationMargin"/> now only marks the server-side hold of the
    /// expiry for that re-add (BuffLifecycle.TickBuffs), never the wire.
    /// </summary>
    private static float WireDuration(BuffState buff) =>
        Float(buff.ExpiresAt);

    /// <summary>
    /// Batch 909 (owner, 19 November 2026: True Grit's ring "restarts at every +1"). The running time an add carries: how long the buff's timer has
    /// run since it was last started (<see cref="BuffState.TimerSpan"/>). The stock client's buff add (0xBF) and count update (0x1F) hand the duration
    /// and this running time to the instance's resize (126 the client, lol132.exe: start = now - running, end = now +
    /// duration), and the HUD draws the ring over end - start. A stack that keeps its timer (<c>BUFF_STACKS_AND_CONTINUE</c>: Graves' True Grit
    /// raise, the potions, Ahri's two) or a count that falls on a running timer therefore keeps the ring's total; with 0 the ring restarted at
    /// the time left. A fresh add or a restart carries 0. Reconstruction: retail's server code for the field is not in the client; the handlers are.
    /// </summary>
    private static float WireRunning(BuffState buff) => Float(Math.Max(0.0, buff.TimerSpan - buff.ExpiresAt));

    public void RenewBuff(Entity unit, BuffState buff)
    {
        if (IsReferenceReady(unit) && ReachesClient(buff))
            Enqueue(SpellPackets.RenewBuff(unit.NetId, checked((byte)buff.WireSlot), WireDuration(buff), buff.CasterNetId));
    }

    /// <summary>
    /// Batch 399 (Reconstruction): the other live instances of the overlapping group <paramref name="buff"/> belongs to and that reach the client
    /// (same name, same caster, same wire slot).
    /// </summary>
    private List<BuffState> OverlapGroup(Entity unit, BuffState buff) =>
        unit.Buffs.Where(member => !ReferenceEquals(member, buff) && member.Overlapping && member.WireSlot == buff.WireSlot &&
            member.HasName(buff.Name) && member.CasterNetId == buff.CasterNetId && ReachesClient(member)).ToList();

    // 1.0.0.150: the stack drops whose count update waits for their holder's pass (BeginStackDrop), by holder.
    private (Entity Unit, BuffState Buff)? _droppingStack;
    private readonly Dictionary<uint, List<BuffState>> _heldStackDrops = new();

    /// <summary>
    /// 1.0.0.150 (Riot 150/151 replays, 20 December 2026): a script that takes stacks off a buff that stays (<c>BBSpellBuffRemove</c> of one of
    /// several stacks) changes the server's count at once, but Riot's server sent the lower count (0x1C) on the holder's next pass, 0 to 8 frames
    /// after the cast: Irelia's Transcendent Blades (IreliaTranscendentBladesSpell, 110 drops spread over 0 to 8 frames, 8 to 20 per frame),
    /// Corki's Missile Barrage (spread the same; the drops in the cast's frame are the ResetDuration restarts, whose add carries the count) and
    /// Teemo's mushroom charges (7 to 12 frames after the cast answer: the cast frame at 0.25 s, then the pass). The last stack's removal
    /// is not held (Irelia: 30 of 35 in the cast's frame): <see cref="Bb.BbBuffRuntime"/> opens this scope for a drop that leaves stacks only.
    /// Ours sent the count in the cast's frame. A change of that buff before the pass (an add, a renewal, its removal) carries the state itself:
    /// the held update is dropped. A holder with no update pass (no line in <c>SpellSystem</c>) is not held.
    /// </summary>
    public void BeginStackDrop(Entity unit, BuffState buff) => _droppingStack = (unit, buff);

    public void EndStackDrop() => _droppingStack = null;

    public void OnHolderPass(Entity unit)
    {
        if (!_heldStackDrops.Remove(unit.NetId, out var held)) return;
        foreach (var buff in held)
            if (unit.Buffs.Contains(buff) && buff.Stacks > 0) SendBuffDelta(unit, buff, added: true, count: buff.Stacks);
    }

    /// <summary>
    /// 1.0.0.150 (20 December 2026): one BBSpellBuffAdd with NumberOfStacks above one goes out as one add that carries the count, as Riot's server
    /// sent it. Replays 150: IreliaTranscendentBladesSpell 8 adds of count 4, EliseSpiderlingsReady 27 of 2 to 4, TeemoMushrooms 14 of 2 and 3,
    /// MissileBarrage, EzrealRisingSpellForce, RegenerationPotion; none of those adds is followed by count updates of the same slot in the same
    /// frame. BbBuffRuntime.Add makes that many applications, one stack each, and each one sent its own delta (an add of count 1 and the
    /// updates 2, 3, 4 in one frame). While the scope this opens is open, the buff deltas of an add are held per unit and slot and only the last
    /// one goes out, when the scope closes; a remove in the scope first sends what is held for its slot.
    /// </summary>
    public IDisposable BeginStackedAdd()
    {
        _stackedAddDepth++;
        return new StackedAddScope(this);
    }

    private sealed class StackedAddScope(ProtocolSpellEffectSink sink) : IDisposable
    {
        private bool _closed;

        public void Dispose()
        {
            if (_closed) return;
            _closed = true;
            if (--sink._stackedAddDepth > 0) return;
            var held = sink._stackedAdds.Values.ToList();
            sink._stackedAdds.Clear();
            foreach (var (unit, buff, count) in held) sink.SendBuffDeltaNow(unit, buff, added: true, count);
        }
    }

    private int _stackedAddDepth;
    private readonly Dictionary<(uint Unit, int Slot), (Entity Unit, BuffState Buff, int Count)> _stackedAdds = [];

    public void SendBuffDelta(Entity unit, BuffState buff, bool added, int count = 1)
    {
        if (!ReachesClient(buff)) return;
        if (_stackedAddDepth > 0)
        {
            var key = (unit.NetId, buff.Overlapping ? buff.WireSlot : buff.Slot);
            if (added)
            {
                _stackedAdds.Remove(key);
                _stackedAdds.Add(key, (unit, buff, count));
                return;
            }
            if (_stackedAdds.Remove(key, out var pending)) SendBuffDeltaNow(pending.Unit, pending.Buff, added: true, pending.Count);
        }
        SendBuffDeltaNow(unit, buff, added, count);
    }

    private void SendBuffDeltaNow(Entity unit, BuffState buff, bool added, int count)
    {
        if (_heldStackDrops.TryGetValue(unit.NetId, out var heldDrops) && heldDrops.Remove(buff) && heldDrops.Count == 0)
            _heldStackDrops.Remove(unit.NetId);
        if (added && !buff.Overlapping && _droppingStack is { } dropping && ReferenceEquals(dropping.Unit, unit) && ReferenceEquals(dropping.Buff, buff))
        {
            if (!_heldStackDrops.TryGetValue(unit.NetId, out var list)) _heldStackDrops[unit.NetId] = list = [];
            list.Add(buff);
            return;
        }
        // Batch 181: the add and the remove carry the name the client holds data for (GameData.ClientBuffName), never two hashes.
        var nameHash = SpellPackets.BuffNameHash(_data.ClientBuffName(buff.Name));
        if (buff.Overlapping)
        {
            // Batch 399 (Reconstruction): one client icon per overlapping group, whose count is the number of live instances. Each change
            // sends the group's state on the group's wire slot: an add to a copy the client holds becomes a count update there
            // (ReplicationDelivery.AsHeldBuffUpdate, 0x1F), and the group's last removal is the only 0x7F. The duration is the longest-lived
            // instance's, which is the time the copy has left.
            var members = OverlapGroup(unit, buff);
            if (added) members.Add(buff);
            if (members.Count == 0)
            {
                Enqueue(SpellPackets.RemoveBuff(unit.NetId, checked((byte)buff.WireSlot), nameHash));
                return;
            }
            var lead = members.OrderByDescending(member => member.ExpiresAt).First();
            if (lead.Payload.WirePackage150 != 0) _buffPackages[((ulong)unit.NetId << 8) | (byte)buff.WireSlot] = lead.Payload.WirePackage150;
            Enqueue(SpellPackets.AddBuff(new BuffAdd(unit.NetId, checked((byte)buff.WireSlot),
                lead.Payload.WireBuffType ?? (byte)lead.Type, nameHash,
                WireDuration(lead), lead.CasterNetId, checked((byte)members.Count),
                IsHidden: lead.HiddenOnClientByte)));
            if (added) SendBuffTooltip(unit, buff);
            return;
        }
        if (added && buff.Payload.WirePackage150 != 0) _buffPackages[((ulong)unit.NetId << 8) | (byte)buff.Slot] = buff.Payload.WirePackage150;
        var packet = added
            ? SpellPackets.AddBuff(new BuffAdd(unit.NetId, checked((byte)buff.Slot),
                buff.Payload.WireBuffType ?? (byte)buff.Type, nameHash,
                WireDuration(buff), buff.CasterNetId, checked((byte)Math.Max(0, count)),
                IsHidden: buff.HiddenOnClientByte, RunningTime: WireRunning(buff)))
            : SpellPackets.RemoveBuff(unit.NetId, checked((byte)buff.Slot), nameHash);
        if (added && buff.Payload.WireMeetsLapsed) packet = packet.AsLapsedBuffRenewal();
        if (added && buff.Payload.RenewsByCount150 == true) packet = packet.AsCountRenewal();
        // Batch 405: a toggle carrier's add names the slot it toggles, so the delivery can send it behind that slot's swap.
        if (added && buff.Payload.ToggleSlot is { } toggleSlot) _queue.EnqueueToggleCarrier(packet, unit.NetId, toggleSlot);
        else Enqueue(packet);
        if (added) SendBuffTooltip(unit, buff);
    }

    public void SendBuffTooltip(Entity unit, BuffState buff)
    {
        if (ReachesClient(buff) &&
            buff.WireSlot is >= 0 and < SpellPackets.MaxBuffTooltipSlots &&
            BuffEffectService.TryGetBuffTooltipValues(buff,
                out var value0, out var value1, out var value2))
        {
            // Buff selectors are raw slots; unlike spellbook selectors they
            // are not offset by 60. An overlapping instance names its group's slot (batch 399).
            Enqueue(SpellPackets.BuffTooltipVariables(unit.NetId, buff.WireSlot,
                Float(value0), Float(value1), Float(value2)));
        }
    }

    public void SendShieldDelta(Entity unit, double amount) =>
        Enqueue(SpellPackets.ModifyShield(unit.NetId, Float(amount)));

    public void SendShieldDelta(Entity unit, double amount, bool physical, bool magic, bool noFade) =>
        Enqueue(SpellPackets.ModifyShield(unit.NetId, Float(amount), physical, magic, noFade));

    public void PauseAnimation(Entity unit, bool paused) =>
        Enqueue(SpellPackets.PauseAnimation(unit.NetId, paused));

    public void SendEvolve(Entity unit) =>
        Enqueue(CombatPackets.HeroEvolve(unit.NetId, unit.EvolvePoints, unit.EvolveFlags, _syncIds.Next(unit.NetId)));

    public void SendItemUse(Entity unit, int slot, int items, int charges) =>
        Enqueue(ItemsPackets.UseItem(unit.NetId, slot, items, charges));

    public void SendLevelUpSpell(Entity unit, int slot) =>
        Enqueue(SpellPackets.LevelUpSpell(unit.NetId, slot));

    public void SendTargetableToTeam(Entity unit) =>
        Enqueue(CombatPackets.UnitTargetableStatus(unit));

    public void SendColorRemap(bool fadeIn, float fadeTime, int teamId, uint color, float maxWeight) =>
        _queue.Enqueue(SpellPackets.ColorRemapFx(fadeIn, fadeTime, teamId, color, maxWeight), global: true);

    public void SendVoiceOverride(Entity unit, string? suffix) =>
        Enqueue(SpellPackets.ChangeCharacterVoice(unit.NetId, suffix));

    public void SendParColorOverride(Entity unit, ParColorOverride? value) =>
        Enqueue(SpellPackets.ChangeParColorOverride(unit.NetId, value));

    private void Enqueue(PlaintextPacket packet) => _queue.Enqueue(packet);

    private static float Float(double value)
    {
        if (!double.IsFinite(value) || value < float.MinValue || value > float.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(value));
        return (float)value;
    }
}

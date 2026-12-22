using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Network.Protocol;
using Amberline.Simulation.Spells;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Simulation.Maps;

/// <summary>
/// NOT RETAIL. What the clients are shown of the Shadow Altars: their meter, chains, capture beams, lanterns, ghosts, minimap icons and team.
/// The 1.0.0.150 client ships every asset and no rule (the TreelineLantern* scripts are preloads only), so this follows RiotZed's Sundial
/// server (MIT, src/core/game_treeline.cpp and brain/claims/map.tt.*), whose capture traffic is read from recordings of Riot's 3.10 and 3.15
/// servers, with the names checked in the 1.0.0.150 client files:
/// <list type="bullet">
/// <item>The meter is the altar's mana (TT_Buffplat_L/R BaseMP 60000). Its idle particle rune_light_shards_left/right.troy reads flex 0:
/// two thirds is the dark third of its texture, 1 the blue third, one third the red one (Sundial map.tt.altar-meter). The flex is bound to the
/// unit's own resource by 0xDB mode 1 (<see cref="DominionPackets.CapturePointEvent"/>); without it the flex reads 0 and the shards are fully
/// blue, which is the full meter seen in game on 19 December 2026.</item>
/// <item>Locked from the start: tt_lock_neutral_l/r.troy, the buff TreelineLanternLock, the idle played as LockLoop1, minimap icon
/// AltarInitial. At the unlock: tt_unlock_neutral_l/r.troy, icon AltarUnlocked; 0.25 s later UnlockSequence and
/// tt_audio-altar_west/east_unlocked.troy.</item>
/// <item>While a team captures: tt_capturebeam_blue/purple.troy on each capturing champion, tt_capture_sound_left/right.troy on the altar
/// and treelinebuff1-9.troy, one per ninth of the capture (the preloads of TreelineLanternCap and TreelineLantern1-9).</item>
/// <item>At a capture: UnitChangeTeam, icon AltarLocked, tt_ghost(left|right)(blue|purple).troy and a voice line
/// (tt_vo_l/r_&lt;champion&gt;.troy for Elise, Evelynn, Hecarim, Karthus, Mordekaiser and Yorick, else generic1 for the match's first capture and
/// generic2 after); 3.1 s later tt_lock and tt_lockcomplete in the owner's colour. When the 90 s lock ends: tt_unlock in the owner's colour,
/// then UnlockSequence, the unlock sound and tt_altar_owned_blue/purple.troy.</item>
/// </list>
/// Reconstruction (Sundial marks the same points unknown): the meter's rest at two thirds and its direction per team, and which voice comes
/// first. Not done: tt_altar_chara_blue/purple.troy (a TreelineLanternLock preload no source places).
/// <para>
/// Checked against Riot's own traffic (20 December 2026): the three 1.0.0.151 Twisted Treeline spectator replays (LoLReplay, archive.org
/// lrpkts_420.7z; the 151 notes change the altars' unlock to 3:00 and their kill gold, nothing else of theirs). From them: every altar effect
/// and buff goes under the package [Character]TT_Buffplat_L00, the right altar's too; the effects carry flag 0x20 and a fixed orientation per
/// altar (<see cref="Orientation"/>); each altar is turned by FaceDirection (<see cref="Facing"/>); the meter is CapturePointEvent mode 2
/// (the smoothed resource flex) with index 0; the altar holds TreelineLanternPostLockNeutral from its spawn and the capturing team's
/// TreelineLanternPostLockOrder/Chaos from a capture; the lantern (treelinebuffN) shows the owner (5 neutral, 9 Order, 1 Chaos) from the
/// opening and steps one toward the capturing team per third of a capture of an owned altar; a champion capturing holds
/// TreelineLanternCap, its beam is bound to it at BUFFBONE_GLB_GROUND_LOC and aimed at the altar, the capture sound is bound to the altar and
/// aimed at it; a capture stops the altar's animation and pays the capturing champion 80 gold (UnitAddGold from no unit). The 0.26 s and
/// 3.1 s delays are the replays'. Left out: the 0.5 s buff whose name hash (0x0c4bf8ac) no 1.0.0.150 file has, the two perception bubbles
/// put on the capturer (radius 400 and 50, 20 s, to the altar's holder; added and removed with that same 0.5 s buff, so they go with it:
/// no 150 source says standing on an altar reveals), tt_lockcomplete_neutral_l/r.troy (absent from the 150
/// client), the altars' height (Riot -128.8, ours the floor's) and the AltarLocked icon Riot shows for 0.13 s before AltarInitial.
/// </para>
/// </summary>
public sealed partial class TwistedTreelineScript
{
    private const double LockEffectDelay = 3.1;
    private const double OpenDelay = 0.26;
    private const string LockBuff = "TreelineLanternLock";
    private const string NeutralPostLockBuff = "TreelineLanternPostLockNeutral";
    private const string CaptureBuff = "TreelineLanternCap";
    private const double CaptureGold = 80.0;
    private const ushort EffectFlags = 0x20;

    /// <summary>[Character]TT_Buffplat_L00: the package of every altar effect in Riot's replays, the right altar's included.</summary>
    private static readonly uint AltarPackage = Patch150Wire.CharacterPackageHash("TT_Buffplat_L", 0);

    /// <summary>The orientation of every effect of an altar in Riot's replays (the FX entry's direction @0x28).</summary>
    private Position3 Orientation(AltarState altar) => ReferenceEquals(altar, Altars[0])
        ? new Position3(-0.6192036867141724, 0.0, -0.7852303981781006)
        : new Position3(-0.8302364945411682, 0.0, -0.5574113130569458);

    /// <summary>The altar's FaceDirection in Riot's replays (sent at its spawn and again with its animation states).</summary>
    private Position3 Facing(AltarState altar) => ReferenceEquals(altar, Altars[0])
        ? new Position3(-0.5579243898391724, -0.019714636728167534, -0.8296576142311096)
        : new Position3(-0.5579237937927246, -0.01971464417874813, 0.8296579718589783);

    private static string PostLockBuff(Team team) => team == Team.Order ? "TreelineLanternPostLockOrder" : "TreelineLanternPostLockChaos";

    /// <summary>Gives a champion the capture gold (the match's award); null pays nothing.</summary>
    public Action<Entity, double>? AwardGold { get; init; }
    private static readonly string[] AltarVoices = ["Elise", "Evelynn", "Hecarim", "Karthus", "Mordekaiser", "Yorick"];

    /// <summary>The effects' wire; null (a match without clients' effects) shows nothing.</summary>
    public ISpellEffectSink? Effects { get; init; }

    /// <summary>The match's replication sync ids (the altar's mana block); null sends no mana.</summary>
    public Func<uint, uint>? SyncId { get; init; }

    private bool _capturedOnce;
    private readonly Dictionary<uint, HashSet<uint>> _told = [];

    private static string Colour(Team team) => team == Team.Order ? "blue" : team == Team.Chaos ? "purple" : "neutral";

    private string Side(AltarState altar) => ReferenceEquals(altar, Altars[0]) ? "l" : "r";

    private static string Icon(AltarState altar) => !altar.Unlocked ? "AltarInitial" : altar.Locked ? "AltarLocked" : "AltarUnlocked";

    /// <summary>An effect standing on the altar (unbound, the altar its target), replacing the one in <paramref name="slot"/>; null only ends it.</summary>
    private void AltarEffect(AltarState altar, ref uint slot, string? name, bool persistent = true)
    {
        if (Effects is not { } effects || altar.Unit is not { } unit) return;
        if (slot != 0)
        {
            effects.KillEffect(slot);
            slot = 0;
        }
        if (name is null) return;
        var id = WithAltarPackage(effects, () => effects.CreateEffect(name, altar.Position, target: altar.Position, targetNetId: unit.NetId,
            direction: Orientation(altar), ownerPosition: altar.Position, persistent: persistent, flags: EffectFlags));
        if (persistent) slot = id;
    }

    private static uint WithAltarPackage(ISpellEffectSink effects, Func<uint> create)
    {
        var before = effects.EffectPackage;
        effects.EffectPackage = AltarPackage;
        try { return create(); }
        finally { effects.EffectPackage = before; }
    }

    /// <summary>
    /// Adds one of the altars' buffs (the altar's lock and post-lock, the capture, the team's tier) as Riot's 150 server did in the
    /// 1.0.0.151 Twisted Treeline replays (0b45a6be, 6204835c, 8c52f4f3): BuffAdd2 under the package [Character]TT_Buffplat_L00 for both
    /// altars, type Aura, one stack, replacing an existing one. A plain shipped-buff add has no script run behind it and went out under
    /// [Shared].
    /// </summary>
    private BuffState? AddAltarBuff(Entity holder, string name, double duration, Entity? caster = null, bool hidden = false)
    {
        if (_unitScripts.Buffs is not { } buffs) return null;
        buffs.WirePackageOverride150 = AltarPackage;
        try
        {
            return buffs.Add(new BbBuffRequest(holder, caster ?? holder, name, (int)Amberline.Scripting.BuildingBlocks.Runtime.BbBuffAddType.BUFF_REPLACE_EXISTING,
                (int)BuffType.Aura, 1, duration, 0.0, false, new Amberline.Scripting.BuildingBlocks.Runtime.BbTable(), HiddenOnClient: hidden));
        }
        finally { buffs.WirePackageOverride150 = 0; }
    }

    private void PresentCreated(AltarState altar)
    {
        if (altar.Unit is not { } unit) return;
        // The meter at rest.
        unit.Mana = unit.MaxMana * 2.0 / 3.0;
        altar.SentMana = unit.Mana;
        AltarEffect(altar, ref altar.LockFx, $"tt_lock_neutral_{Side(altar)}.troy");
        AddAltarBuff(unit, NeutralPostLockBuff, Permanent);
        AddAltarBuff(unit, LockBuff, AltarUnlockSeconds);
        SetLockedAnimation(altar, true);
        Effects?.SendFaceDirection(unit, Facing(altar));
    }

    private void SetLockedAnimation(AltarState altar, bool locked)
    {
        if (altar.Unit is not { } unit) return;
        unit.ScriptAnimationOverrides.Clear();
        if (locked) unit.ScriptAnimationOverrides["Idle1"] = "LockLoop1";
        Effects?.SetAnimationStates(unit, unit.ScriptAnimationOverrides.Select(pair => (pair.Key, pair.Value)).ToArray());
    }

    private void SendIcon(AltarState altar)
    {
        if (altar.Unit is { } unit) Send?.Invoke(SpawnPackets.UnitSetMinimapIcon(unit.NetId, Icon(altar)));
    }

    /// <summary>The opening unlock, the delayed chains of a capture, the end of a lock and the altar's opening after either unlock.</summary>
    private void PresentTimers(AltarState altar, double now)
    {
        if (altar.Unit is not { } unit) return;
        if (!altar.Unlocked && now >= AltarUnlockSeconds)
        {
            altar.Unlocked = true;
            AltarEffect(altar, ref altar.LockFx, null);
            AltarEffect(altar, ref altar.UnlockFx, $"tt_unlock_neutral_{Side(altar)}.troy");
            _unitScripts.Buffs?.Remove(unit, LockBuff, null);
            altar.OpenDue = now + OpenDelay;
            SendIcon(altar);
        }
        if (altar.LockEffectDue > 0.0 && now >= altar.LockEffectDue)
        {
            altar.LockEffectDue = 0.0;
            var lockName = $"{Colour(altar.Owner)}_{Side(altar)}.troy";
            AltarEffect(altar, ref altar.LockFlashFx, "tt_lockcomplete_" + lockName);
            AltarEffect(altar, ref altar.LockFx, "tt_lock_" + lockName);
        }
        if (altar.Locked && now >= altar.LockedUntil)
        {
            altar.Locked = false;
            altar.LockEffectDue = 0.0;
            AltarEffect(altar, ref altar.LockFlashFx, null);
            AltarEffect(altar, ref altar.LockFx, null);
            AltarEffect(altar, ref altar.UnlockFx, $"tt_unlock_{Colour(altar.Owner)}_{Side(altar)}.troy");
            _unitScripts.Buffs?.Remove(unit, LockBuff, null);
            altar.OpenDue = now + OpenDelay;
            SendIcon(altar);
        }
        if (altar.OpenDue > 0.0 && now >= altar.OpenDue)
        {
            altar.OpenDue = 0.0;
            SetLockedAnimation(altar, false);
            Effects?.PlayAnimation(unit, "UnlockSequence", lockAnimation: true, blend: false);
            AltarEffect(altar, ref altar.UnlockSoundFx, ReferenceEquals(altar, Altars[0]) ? "tt_audio-altar_west_unlocked.troy" : "tt_audio-altar_east_unlocked.troy");
            if (altar.Owner != Team.Neutral) AltarEffect(altar, ref altar.OwnedFx, $"tt_altar_owned_{Colour(altar.Owner)}.troy");
            altar.Opened = true;
            ShowLantern(altar, LanternOf(altar), renew: true);
        }
    }

    /// <summary>The capture in progress: the beams of <paramref name="capturers"/>, the capture sound, the lantern and the meter.</summary>
    private void PresentCapture(AltarState altar, IReadOnlyList<Entity> capturers)
    {
        if (altar.Unit is not { } unit) return;
        if (Effects is { } effects)
        {
            foreach (var (hero, beam) in altar.Beams.ToArray())
            {
                if (capturers.Any(capturer => capturer.NetId == hero)) continue;
                effects.KillEffect(beam);
                altar.Beams.Remove(hero);
                if (_world.Get(hero) is { } gone) _unitScripts.Buffs?.Remove(gone, CaptureBuff, null);
            }
            foreach (var hero in capturers)
            {
                if (altar.Beams.ContainsKey(hero.NetId)) continue;
                // Riot: aimed at the altar, bound to the champion at its ground bone.
                altar.Beams[hero.NetId] = WithAltarPackage(effects, () => effects.CreateEffect($"tt_capturebeam_{Colour(hero.Team)}.troy",
                    hero.Position, target: altar.Position, targetNetId: unit.NetId, bindNetId: hero.NetId, ownerPosition: altar.Position,
                    boneName: "BUFFBONE_GLB_GROUND_LOC", persistent: true, flags: EffectFlags));
                // Riot: hidden (the buff has no icon in the 1.0.0.150 client), cast by the altar. Shown, it put an empty icon in the
                // capturing champion's buff bar (owner, 0.1.20, 20 December 2026).
                AddAltarBuff(hero, CaptureBuff, Permanent, caster: unit, hidden: true);
            }
            var sounding = capturers.Count > 0;
            if (sounding != (altar.CaptureSoundFx != 0))
            {
                if (altar.CaptureSoundFx != 0) effects.KillEffect(altar.CaptureSoundFx);
                altar.CaptureSoundFx = 0;
                // Riot: bound to the altar and aimed at the first capturing champion, flags 0x120.
                if (sounding)
                {
                    var hero = capturers[0];
                    altar.CaptureSoundFx = WithAltarPackage(effects, () => effects.CreateEffect(
                        $"tt_capture_sound_{(ReferenceEquals(altar, Altars[0]) ? "left" : "right")}.troy", altar.Position, target: hero.Position,
                        targetNetId: hero.NetId, bindNetId: unit.NetId, ownerPosition: hero.Position, persistent: true, flags: 0x120));
                }
            }
            if (altar.Opened) ShowLantern(altar, LanternOf(altar), renew: false);
        }
        var toward = altar.Capturing == Team.Order ? 1.0 : altar.Capturing == Team.Chaos ? -1.0 : 0.0;
        var mana = unit.MaxMana * (2.0 + toward * Math.Clamp(altar.Progress, 0.0, 1.0)) / 3.0;
        unit.Mana = mana;
        // Every server step the meter moves (30 a second), and nothing while it holds (contested, locked, at rest). The 1.0.0.150 client draws
        // the flex from the unit's mana as it last arrived, with no smoothing of its own (the mode 1 flex value, vtable 0xaf7854, GetValue
        // 0x98ced0, calls the unit's resource-share getter at every draw; Sundial map.tt.altar-meter, PARFlexValue::GetValue, the same in
        // 4.17), so the meter is as smooth as its updates. Sent only past a sixtieth of the third (6 a second over an 8 s capture), it moved
        // in visible jumps (owner, 0.1.15, 19 December 2026).
        if (mana == altar.SentMana) return;
        altar.SentMana = mana;
        if (Send is { } send && SyncId is { } syncId) send(CombatPackets.ReplicationPar(unit.NetId, (float)mana, (float)unit.MaxMana, syncId(unit.NetId)));
    }

    private void PresentCaptured(AltarState altar, Team before, Entity? capturer, double now)
    {
        if (altar.Unit is not { } unit) return;
        PresentCapture(altar, []);
        AltarEffect(altar, ref altar.UnlockFx, null);
        AltarEffect(altar, ref altar.UnlockSoundFx, null);
        AltarEffect(altar, ref altar.OwnedFx, null);
        altar.Locked = true;
        altar.OpenDue = 0.0;
        altar.LockEffectDue = now + LockEffectDelay;
        unit.Team = altar.Owner;
        Send?.Invoke(SpawnPackets.UnitChangeTeam(unit.NetId, altar.Owner));
        SendIcon(altar);
        // Riot: the lock after a capture is hidden, the first one (until the altars open) is not.
        AddAltarBuff(unit, LockBuff, AltarLockSeconds, hidden: true);
        if (before is Team.Order or Team.Chaos) _unitScripts.Buffs?.Remove(unit, PostLockBuff(before), null);
        AddAltarBuff(unit, PostLockBuff(altar.Owner), Permanent);
        Effects?.StopAnimation(unit, blend: false);
        SetLockedAnimation(altar, true);
        if (capturer is not null && AwardGold is { } award)
            award(capturer, CaptureGold);
        ShowLantern(altar, LanternOf(altar), renew: true);
        var west = ReferenceEquals(altar, Altars[0]);
        uint once = 0;
        AltarEffect(altar, ref once, $"tt_ghost{(west ? "left" : "right")}{Colour(altar.Owner)}.troy", persistent: false);
        var voice = capturer is not null && AltarVoices.Contains(capturer.ChampionName, StringComparer.OrdinalIgnoreCase)
            ? capturer.ChampionName.ToLowerInvariant() : _capturedOnce ? "generic2" : "generic1";
        AltarEffect(altar, ref once, $"tt_vo_{Side(altar)}_{voice}.troy", persistent: false);
        _capturedOnce = true;
    }

    /// <summary>
    /// The lantern's step in Riot's replays: the owner's (5 neutral, 9 Order, 1 Chaos), and while the other team captures an owned altar, one
    /// step toward that team from the capture's start and one more per third of it (1 -> 2, 3, 4, then 9 at the capture). A capture of the
    /// neutral altar shows no step before it ends.
    /// </summary>
    private static int LanternOf(AltarState altar)
    {
        var owned = altar.Owner == Team.Order ? 9 : altar.Owner == Team.Chaos ? 1 : 5;
        if (altar.Owner == Team.Neutral || altar.Capturing == Team.Neutral || altar.Capturing == altar.Owner) return owned;
        var steps = 1 + Math.Clamp((int)(altar.Progress * 3.0), 0, 2);
        return owned + (altar.Capturing == Team.Order ? steps : -steps);
    }

    private void ShowLantern(AltarState altar, int step, bool renew)
    {
        if (!renew && step == altar.Lantern) return;
        altar.Lantern = step;
        AltarEffect(altar, ref altar.LanternFx, $"treelinebuff{step}.troy");
    }

    /// <summary>
    /// What a client is owed when it first holds an altar (its creation carries none of it): the meter's binding to the altar's mana, its
    /// minimap icon and, once held, its team. Sent again to a client that lost the unit and holds it anew (a reconnect).
    /// </summary>
    public IReadOnlyList<PlaintextPacket> FirstSightState(uint heroNetId, IReadOnlySet<uint> known)
    {
        List<PlaintextPacket>? packets = null;
        if (!_told.TryGetValue(heroNetId, out var told)) _told[heroNetId] = told = [];
        for (var index = 0; index < Altars.Count; index++)
        {
            if (Altars[index].Unit is not { } unit) continue;
            if (!known.Contains(unit.NetId))
            {
                told.Remove(unit.NetId);
                continue;
            }
            if (!told.Add(unit.NetId)) continue;
            packets ??= [];
            packets.Add(DominionPackets.CapturePointEvent(unit.NetId, 0, 0, DominionPackets.CapturePointFlexMode.SmoothedPar));
            packets.Add(SpellPackets.FaceDirection(unit.NetId, Facing(Altars[index])));
            if (Altars[index].Owner != Team.Neutral) packets.Add(SpawnPackets.UnitChangeTeam(unit.NetId, Altars[index].Owner));
            packets.Add(SpawnPackets.UnitSetMinimapIcon(unit.NetId, Icon(Altars[index])));
        }
        return packets ?? (IReadOnlyList<PlaintextPacket>)[];
    }
}

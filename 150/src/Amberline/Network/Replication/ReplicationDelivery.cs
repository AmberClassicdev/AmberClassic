using Amberline.Core;
using Amberline.Network.Protocol;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Neutral;
using Amberline.Simulation.Spells.Champions;
using System.Buffers.Binary;

namespace Amberline.Network.Replication;

/// <summary>
/// Typed observer delivery for one match. A single instance owns a world and
/// is expected to be pumped by one match thread; transports may be native or a
/// capture sink, but are never shared across observers.
/// </summary>
public sealed partial class ReplicationDelivery : IReplicationIntentQueue
{
    private readonly List<ReplicationObserver> _observers = new();
    private readonly List<ReplicationMessage> _pending = new();
    // Reconstruction (batch 389): each buff add or remove of this flush that pairs with another one, mapped to its partner and whether it is the
    // first of the two in queue order (see PairBuffDeltas). Rebuilt before each routing pass, cleared with the queue.
    private readonly Dictionary<PacketReplicationMessage, (PacketReplicationMessage Partner, bool First)> _buffPartners =
        new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<uint, (EffectCreateReplicationMessage Effect, double CreatedAt)> _persistentEffects = new();
    private readonly Dictionary<(uint Actor, uint Change), CharacterDataReplicationMessage> _characterData = new();
    // A shrine is a pre-placed turret whose team-visibility bit is managed by
    // the source's pre-combat turret-vision phase.  Keep this per team and
    // per shrine so a target-valid reveal does not get immediately undone by
    // the ordinary raw-visibility pass in the same flush.
    private readonly HashSet<(ulong ObserverId, uint NetId)> _preparedShrines = new();
    // NOT RETAIL (batch 729 follow-up): the units a spring showed to an observer in this flush (RefreshObserver). Their death reaches that observer
    // in the same flush, as it would reach one that knew the unit before the step.
    private readonly HashSet<(ReplicationObserver Observer, uint NetId)> _springRevealed = new();
    private readonly HashSet<uint> _managedBallIds = new();
    private readonly HashSet<Team> _noRenderBallTeams = new();
    private readonly HashSet<uint> _queuedTemplateIds = new();
    // Pets whose spawn broadcast (0x3C) already went out: the spawn is one event, so a viewer that learns the owner later meets the pet at first sight.
    private readonly HashSet<uint> _announcedPetSpawns = new();
    // What the stock client's per-unit, per-channel replication store holds after the
    // first-sight/reveal stats this flush sent (highest sync id and applied mask per channel).
    // A queued 0xCC that only repeats those fields under a lower sync id is dropped by the
    // client (OnNetReceive applies a block only if stored < incoming), so it is not sent.
    private readonly Dictionary<(ReplicationObserver Observer, uint NetId), (uint[] Sync, uint[] Applied)> _freshReplication = new();
    // Patch 132: the targetability (0xF4: IsTargetable, IsTargetableToTeam) those fresh packets gave each unit this flush (see IsSupersededByFreshReplication).
    private readonly Dictionary<(ReplicationObserver Observer, uint NetId), (byte Targetable, uint ToTeam)> _freshTargetability = new();
    private readonly Dictionary<ReplicationObserver, List<PlaintextPacket>> _deferredLeaves = new();
    private readonly HashSet<(ReplicationObserver Observer, uint NetId)> _forcedMoveReanchors = new();
    // Lane minions whose reveal this flush already sent the observer their live route. A 0xC1 queued earlier
    // for the same minion (such as the wave-spawn route) would only repeat it.
    private readonly HashSet<(ReplicationObserver Observer, uint NetId)> _revealedMinionRoutes = new();
    private readonly Dictionary<(ReplicationObserver Observer, uint NetId),
        (ForcedMoveState Move, Position2 Position, Position2 Destination, bool TargetVisible)> _leeFollowDashes = new();
    private readonly Dictionary<(ReplicationObserver Observer, uint NetId), bool> _leeDashSent = new();
    // Patch 150: the attack sequence (AttackWire150) whose first packet each client got for each unit; kept while the unit stays in the
    // client's sight (PruneAttackSequences).
    private readonly Dictionary<(ReplicationObserver Observer, uint NetId), uint> _attackSequences = new();

    public ReplicationDelivery(
        WorldState world,
        IReplicationServices services,
        IVisionEnvironment environment,
        Func<Team, IEnumerable<VisionProvider>> additionalProviders,
        Func<Team, Position2, bool> revealsStealth,
        Func<double>? simulationTime = null,
        Func<uint, uint>? nextSyncId = null)
    {
        World = world ?? throw new ArgumentNullException(nameof(world));
        Services = services ?? throw new ArgumentNullException(nameof(services));
        Environment = environment ?? throw new ArgumentNullException(nameof(environment));
        AdditionalProviders = additionalProviders ?? throw new ArgumentNullException(nameof(additionalProviders));
        RevealsStealth = revealsStealth ?? throw new ArgumentNullException(nameof(revealsStealth));
        SimulationTime = simulationTime ?? (() => World.Clock.Now());
        NextSyncId = nextSyncId ?? (_ => checked((uint)World.Clock.SyncId()));
        // Batch 743 (owner report, 11 November 2026: a Crest of the Ancient Golem with no particle at 45:36): the missile range wraps about
        // 40 minutes in. A live persistent effect keeps its id (the wrap passes over it), and an id handed out again names a new object, so every
        // view forgets the old one: a fire-and-forget effect stays in View.Effects for good (only a destroy takes it out), and the new effect
        // under its id was taken for it, its create and the late-sight replay both skipped, the holder's own client included.
        // ponytail: only the persistent effects count as live; a camp monster's buff particle (NeutralWire, a raw packet) and a fallback buff
        // row (BuffEffectService) can still be passed by the wrap if they outlive it. Hold them here too if one ever does.
        World.Allocator.InUse = _persistentEffects.ContainsKey;
        World.Allocator.Recycled += ForgetRecycledId;
    }

    private void ForgetRecycledId(uint netId)
    {
        foreach (var observer in _observers)
        {
            observer.View.Effects.Remove(netId);
            observer.View.LateCopies.Remove(netId);
            observer.View.Known.Remove(netId);
        }
    }

    public WorldState World { get; }
    public IReplicationServices Services { get; }
    public IVisionEnvironment Environment { get; }
    public ReplicationInstrumentation Instrumentation { get; } = new();
    public List<BallProjection> Balls { get; } = new();
    public Func<Team, IEnumerable<VisionProvider>> AdditionalProviders { get; }
    public Func<Team, Position2, bool> RevealsStealth { get; }
    /// <summary>
    /// Optional authoritative camp state.  Production attaches the jungle
    /// scheduler after composition; capture-only deliveries can remain
    /// neutral-free.  Empty-camp packets are emitted here because this layer
    /// owns ready observers and team LOS providers.
    /// </summary>
    public IReadOnlyDictionary<int, NeutralCampState>? NeutralCamps { get; set; }
    /// <summary>Authoritative simulation clock used by fog and terrain timers.</summary>
    public Func<double> SimulationTime { get; set; }
    private Func<uint, uint> NextSyncId { get; }
    /// <summary>Optional post-visibility diagnostic callback.</summary>
    public Action? AfterVisibilityFlush { get; set; }
    /// <summary>
    /// Pulls a retained last-death snapshot for an owner after each visibility
    /// refresh. This is what lets a newly reconnected dead hero receive the
    /// same immutable snapshot without replaying it to other observers.
    /// </summary>
    public Func<uint, DeathRecapSnapshot?>? DeathRecapSnapshotProvider { get; set; }
    /// <summary>
    /// Batch 472: what an observer is owed for units it has just learned, sent after this flush's creations (map 8: the records of a capture
    /// point whose guardian a returning client did not hold at its reconnect, BehaviorTreeQuestHost.FirstSightState); null on other maps.
    /// </summary>
    public Func<ReplicationObserver, IReadOnlyList<PlaintextPacket>>? FirstSightStateProvider { get; set; }
    /// <summary>
    /// Batch 419 (Reconstruction): a non-persistent effect that Flush sent unbound because its bound unit was dead on the wire (OnWire). The
    /// composition ends it with that unit's corpse (SpellSystem.EndEffectWithUnitCorpse), the placemarker rule.
    /// </summary>
    public event Action<uint, uint>? UnboundEffectAtDeadUnit;
    public IReadOnlyList<ReplicationObserver> Observers => _observers;
    /// <summary>Follows the routes queued for every client (MatchRuntime sets it); null in checks that build a delivery alone.</summary>
    public RouteDrift? RouteDrift { get; set; }
    /// <summary>
    /// 1.0.0.150: a walking unit the clients know, of which no route packet was ever queued: they got its route inside the EnterVisibility (0xB7)
    /// that created it. So are the lane minions of Chaos (WaveScheduler.Spawn sends a route for Order alone) and every minion of the Crystal Scar.
    /// </summary>
    public Action<Entity>? CreatedWithRoute { get; set; }
    /// <summary>
    /// 1.0.0.150: how far the match is behind the wall clock, in seconds, for the step being run (<see cref="Sessions.MatchRuntime.Tick"/>).
    /// The clients walk on while the server is late, so a route that starts where the server has its unit now puts it back by that time.
    /// </summary>
    public double Behind
    {
        get => _behind;
        set
        {
            _behind = value;
            if (value <= LateSeconds)
            {
                _lateSince = null;
                _lateMost = 0.0;
                _slowing = false;
                return;
            }
            // Game time plus the debt is the wall clock.
            var now = SimulationTime() + value;
            _lateSince ??= now;
            if (value <= _lateMost) return;
            _lateMost = value;
            if (now - _lateSince >= PauseSeconds) _slowing = true;
        }
    }
    private double _behind, _lateMost;
    private double? _lateSince;
    private bool _slowing;
    /// <summary>Later than this the match is late: 0.1 s is 32 units at a lane minion's speed.</summary>
    internal const double LateSeconds = 0.1;
    /// <summary>A debt that still grows after this long is no pause: the match runs slower than its clients walk.</summary>
    internal const double PauseSeconds = 1.25;
    /// <summary>A match still late after this long does not catch up from a pause any more: its routes go out as they come.</summary>
    internal const double CatchUpSeconds = 2.5;
    /// <summary>
    /// The match is making up for a pause, its debt no longer grows or has not for long. In the four 1.0.0.150 player replays (29 gaps of 0.30
    /// to 0.51 s in the server's sends) the first route of a walking lane minion after the gap starts where the minion would have been without
    /// it (median gap 2 units, not 107). While the debt keeps growing <see cref="RouteDrift"/> keeps the clients' drawings near the server instead.
    /// </summary>
    internal bool CatchingUp => !_slowing && _lateSince is { } since && SimulationTime() + _behind - since < CatchUpSeconds;
    /// <summary>The part of the debt the clients' drawings are corrected for: none in a match that keeps up.</summary>
    internal double Lateness => Math.Max(0.0, _behind - LateSeconds);

    public void Enqueue(ReplicationMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (RouteDrift is { } drift && message is PacketReplicationMessage { ObserverId: null } routed) drift.Note(routed.Packet);
        if (message is EffectCreateReplicationMessage { Persistent: true, EffectNetId: not 0 } effect)
            _persistentEffects[effect.EffectNetId] = (effect, SimulationTime());
        else if (message is EffectDestroyReplicationMessage destroy)
            _persistentEffects.Remove(destroy.EffectNetId);
        else if (message is CharacterDataReplicationMessage model)
        {
            var key = (model.Actor, model.Change);
            if (model.All)
                foreach (var held in _characterData.Keys.Where(held => held.Actor == model.Actor).ToArray()) _characterData.Remove(held);
            else if (model.SkinName is null) _characterData.Remove(key);
            else _characterData[key] = model;
        }
        // Capture ground sight before later damage/movement in this tick can
        // remove it. Persistent replay keeps the original, current-sight-only
        // message above; creation sight is only valid for this queued event.
        if (message is EffectCreateReplicationMessage { Position: Position2 position } ground &&
            !ground.Packet.EntityReferences.Any(reference =>
                reference.Role != LeaguePacketEntityRole.Create && reference.NetId != 0))
        {
            RefreshManagedBallProjections();
            var teams = new HashSet<Team>();
            foreach (var team in _observers.Where(observer => observer.Ready)
                         .SelectMany(TeamsOf).Distinct())
                if (VisibilityRules.ProvidersRevealEffect(Environment,
                        VisibilityRules.BuildTeamProviders(World, team, Balls, AdditionalProviders), position, ground.FowRadius))
                    teams.Add(team);
            message = ground with { CreationVisibleTeams = teams };
        }
        _pending.Add(message);
        if (message is SpellCastReplicationMessage cast && _castHooks.Count != 0) FollowCast(cast);
    }

    // 1.0.0.150: the packets a cast's own hooks queued (SpellSystem.BeginChampionCast: CharOnSpellCast, BuffOnSpellCast), held for its answer.
    private readonly List<(uint Caster, List<ReplicationMessage> Held)> _castHooks = new();

    /// <summary>Where the packets of a cast's hooks will start in this flush (<see cref="HoldCastHooks"/>).</summary>
    public int CastHooksMark() => _pending.Count;

    /// <summary>
    /// 1.0.0.150 (20 December 2026): what <paramref name="caster"/>'s cast hooks queued since <paramref name="mark"/> goes out after that cast's
    /// answer, as Riot's 150 server sent it. A cast's own hooks run before its answer is queued here (BbChampionModule: the hooks are in
    /// BeginChampionCast); Riot's traffic has the answer first: 50 896 buff adds of the caster in the frame of its cast answer follow it in the
    /// 150/151 replays, and the ones before it are the hits of earlier missiles (Mystic Shot, Barrel Roll). Example: Pick a Card's lock
    /// (GoldCardLock), whose PickACard buff swaps to GoldCardPreAttack in its BuffOnSpellCast. The stop and the path the cast queues after its
    /// hooks keep their place before the answer. A cast that queues no answer releases nothing: the packets stay where they are.
    /// </summary>
    public void HoldCastHooks(uint caster, int mark)
    {
        if (mark < 0 || mark >= _pending.Count) return;
        _castHooks.Add((caster, _pending.GetRange(mark, _pending.Count - mark)));
    }

    private void FollowCast(SpellCastReplicationMessage cast)
    {
        var index = _castHooks.FindIndex(hold => hold.Caster == cast.CasterNetId);
        if (index < 0) return;
        var held = _castHooks[index].Held;
        _castHooks.RemoveAt(index);
        var moved = new List<ReplicationMessage>();
        foreach (var message in held)
        {
            var at = _pending.FindIndex(pending => ReferenceEquals(pending, message));
            if (at < 0 || at >= _pending.Count - 1) continue;
            _pending.RemoveAt(at);
            moved.Add(message);
        }
        _pending.AddRange(moved);
    }


    // A unit that left a client's sight (or died) starts its next attack there afresh: its client may have dropped the swing.
    private void PruneAttackSequences()
    {
        if (_attackSequences.Count == 0) return;
        foreach (var key in _attackSequences.Keys.ToArray())
            if (!key.Observer.Ready || !key.Observer.View.Visible.Contains(key.NetId) || World.Get(key.NetId) is not { Alive: true })
                _attackSequences.Remove(key);
    }

    /// <summary>
    /// 1.0.0.150 (20 December 2026): a cast that summons a unit in the step it is answered goes out before that unit's creation, as Riot's 150
    /// server sent it. The creations of the step's new units leave with the visibility refresh, ahead of the queued messages, so the 0xB2 of
    /// Yorick's YorickSummonRavenous (the child his Ravenous Ghoul's hit casts, whose SelfExecute spawns the ghoul at once) followed the ghoul's
    /// 0xB7 and its YorickRavenousLogic add. Riot's 150/151 replays: in the frames where both appear, the cast comes first 215 times out of 216
    /// for YorickSummonRavenous, 2 of 3 for YorickSummonDecayed, 292 of 292 for SightWard and 15 of 15 for VisionWard. A new unit is one that
    /// no ready observer knew before this step; its summoner is the unit it names as owner (OwnerNetId, WardOwnerNetId). Only the casts of
    /// those summoners move, in their queued order; everything else keeps its place.
    /// </summary>
    private void AnnounceCastsBeforeTheirSummons(ReplicationObserver[] active, IReadOnlyDictionary<Team, TeamVisibilityState> teamState,
        IReadOnlyDictionary<ReplicationObserver, HashSet<uint>> oldVisible)
    {
        if (active.Length == 0 || !_pending.Any(message => message is SpellCastReplicationMessage)) return;
        HashSet<uint>? summoners = null;
        foreach (var entity in World.Entities.Values)
        {
            if (!entity.Alive || entity.UnitType == UnitType.Hero) continue;
            var owner = entity.OwnerNetId != 0 ? entity.OwnerNetId : entity.WardOwnerNetId;
            if (owner == 0 || owner == entity.NetId || active.Any(observer => observer.View.Known.Contains(entity.NetId))) continue;
            (summoners ??= new HashSet<uint>()).Add(owner);
        }
        if (summoners is null) return;
        var early = _pending.Where(message => message is SpellCastReplicationMessage cast && summoners.Contains(cast.CasterNetId)).ToList();
        if (early.Count == 0) return;
        // The use answer of an item goes with its cast (ItemService): Riot's 1.0.0.150 server sent it directly after the cast answer for all 253 wards
        // of the replays, before the ward's creation.
        early = _pending.Where(message => early.Contains(message) || message is PacketReplicationMessage { Packet: var packet } &&
            packet.Plaintext.Length >= 5 && packet.Plaintext.Span[0] == ItemsPackets.UseItemOpcode &&
            summoners.Contains(BinaryPrimitives.ReadUInt32LittleEndian(packet.Plaintext.Span[1..]))).ToList();
        _pending.RemoveAll(early.Contains);
        foreach (var message in early)
            foreach (var observer in active)
            {
                var clocked = SpectatorClock(observer);
                Route(message, observer, teamState[observer.Team], oldVisible[observer]);
                SpectatorClocked(observer, clocked);
            }
    }

    public void Flush()
    {
        _castHooks.Clear();
        RefreshManagedBallProjections();
        QueueHealAnnouncements();
        DropPreDeathStarts();
        MoveHeroDeathsBehindTheirBuffClears();
        AnnounceCastsBeforeTheirSlotRenames();
        MoveToggleCarriersBehindTheirSlotRenames();
        _queuedTemplateIds.Clear();
        _freshReplication.Clear();
        _freshTargetability.Clear();
        _forcedMoveReanchors.Clear();
        _revealedMinionRoutes.Clear();
        _leeDashSent.Clear();
        _springRevealed.Clear();
        PruneAttackSequences();
        foreach (var packet in _pending.OfType<PacketReplicationMessage>())
        {
            var opcode = packet.Packet.Plaintext.Span.Length == 0
                ? (byte?)null : packet.Packet.Plaintext.Span[0];
            if (opcode is 0x3C or 0x67 or 0x81 or 0xA6 or 0x50)
                foreach (var reference in packet.Packet.EntityReferences)
                    if (reference.Role == LeaguePacketEntityRole.Create && reference.NetId != 0)
                        _queuedTemplateIds.Add(reference.NetId);
        }
        Instrumentation.BeginFrame();
        var active = _observers.Where(observer => observer.Ready).ToArray();
        _deferredLeaves.Clear();
        foreach (var observer in active)
            _deferredLeaves[observer] = new List<PlaintextPacket>();
        var teamState = BuildTeamState(active);
        var oldVisible = active.ToDictionary(
            observer => observer,
            observer => new HashSet<uint>(observer.View.Visible));

        // Death and other lifecycle packets are resolved against each observer's old Known set (before the visibility transition), but go
        // out in their place in the step (batch 692): a killing cast's announcement, its teleport and its hit were queued before the death they
        // cause, and the original server sent the cast when it was accepted, before the script's effects (ShadowStep.luaobj: teleport, then
        // BBApplyDamage). Sending the step's deaths first put a cast aimed at a corpse on every client.
        var knownBefore = _pending.Any(message => message is LifecycleReplicationMessage)
            ? active.ToDictionary(observer => observer, observer => new HashSet<uint>(observer.View.Known))
            : null;

        AnnounceCastsBeforeTheirSummons(active, teamState, oldVisible);
        foreach (var observer in active)
        {
            var clocked = SpectatorClock(observer);
            RefreshObserver(observer, ObserverState(observer, teamState));
            if (observer.Spectator) SyncTeamMasks(observer, teamState);
            SpectatorClocked(observer, clocked);
        }
        _announcedPetSpawns.RemoveWhere(id => World.Get(id) is not { Alive: true });
        foreach (var entity in World.Entities.Values)
            if (entity.Alive && IsSpawnedAsPet(entity)) _announcedPetSpawns.Add(entity.NetId);

        PairBuffDeltas();
        foreach (var message in _pending)
        {
            if (message is LifecycleReplicationMessage lifecycle)
            {
                foreach (var observer in active)
                {
                    // Known before the step, and still known (a retirement earlier in the step already ended the unit on this client). A hidden trap
                    // that this step's spring showed to the observer (RefreshObserver) counts as known: its death reaches that observer too.
                    var known = knownBefore![observer];
                    if (!known.Contains(lifecycle.VictimNetId) && !_springRevealed.Contains((observer, lifecycle.VictimNetId)) ||
                        !observer.View.Known.Contains(lifecycle.VictimNetId))
                        continue;
                    var killer = lifecycle.KillerNetId;
                    if (killer == 0 || !known.Contains(killer))
                        killer = lifecycle.VictimNetId;
                    Send(observer, lifecycle.BuildPacket(killer));
                }
                continue;
            }
            var routed = message is EffectCreateReplicationMessage create ? OnWire(create) : message;
            foreach (var observer in active)
            {
                var clocked = SpectatorClock(observer);
                Route(routed, observer, teamState[observer.Team], oldVisible[observer]);
                SpectatorClocked(observer, clocked);
            }
        }

        RefreshLeeFollowDashes(active);

        var layers = _characterData.Values.OrderBy(model => model.Change).ToArray();
        foreach (var observer in active)
        {
            // Repair both a missed push and a missed pop after fog/reconnect. A pop erases only its own layer on the 150 client (SendCharacterData);
            // missing pushes follow, oldest first.
            foreach (var key in observer.View.CharacterData.Where(key =>
                         observer.View.Visible.Contains(key.Actor) && !_characterData.ContainsKey(key)).ToArray())
                SendCharacterData(observer, new(key.Actor, key.Change, null));
            foreach (var model in layers)
                if (observer.View.Visible.Contains(model.Actor) && observer.View.Known.Contains(model.Actor))
                    SendCharacterData(observer, model);
        }

        foreach (var observer in active) SyncBubbleMods(observer);

        foreach (var observer in active) SyncModelScales(observer);

        // Only explicitly retained live effects may appear on late sight or
        // reconnect. Destroy removes them before this replay, even if creation
        // and retirement were queued in the same frame. A copy this replay
        // creates is a late copy: the view missed the creation, which the
        // step's own routing above gives every view that sees it.
        // Batch 947 (Reconstruction; community report, 28 November 2026: enemy spells cast in fog replay when you come into vision): the stock
        // client starts every 0x8D from its beginning (the packet's last float is the instance's lifetime scale, the client,
        // not a time already spent), so a late copy plays the effect as if cast now. A system of single particles with no e-life has shown all it
        // will show by its ShownSeconds (Garen's garen_command_cas, 1.5 s, kept by his buff for its whole length); after that a late copy only
        // plays a finished cast again, so the replay stops there. How retail's server served late observers is not recovered.
        foreach (var (effect, createdAt) in _persistentEffects.Values)
        {
            if (effect.ShownSeconds is { } shown && SimulationTime() - createdAt >= shown) continue;
            var routed = OnWire(effect);
            foreach (var observer in active)
                if (!observer.View.Effects.Contains(effect.EffectNetId))
                {
                    Route(routed, observer, teamState[observer.Team], observer.View.Visible);
                    if (observer.View.Effects.Contains(effect.EffectNetId)) observer.View.LateCopies.Add(effect.EffectNetId);
                }
        }

        if (FirstSightStateProvider is { } owed)
            foreach (var observer in active)
                foreach (var packet in owed(observer))
                    Send(observer, packet);

        // Death recap is owner-private and must follow lifecycle traffic,
        // ordinary queued state (including a temporary-life ForceDead), and
        // this observer's fresh Known set. The provider covers both the death
        // frame and a ready reconnect while the hero remains dead. The
        // per-view generation cursor makes repeated pulls idempotent.
        if (DeathRecapSnapshotProvider is { } provider)
            foreach (var observer in active)
                if (provider(observer.HeroNetId) is { } snapshot)
                    EmitDeathRecap(observer, snapshot.VictimNetId, snapshot);

        // A camp-empty state is a team observation, not a global gameplay
        // packet.  Route it after death/lifecycle traffic so every observer
        // receives a valid ClientId-based 0xCB only after its existing camp
        // member registration and current team LOS are established.
        foreach (var observer in active)
            RefreshNeutralEmpty(observer, teamState[observer.Team]);

        // The source routes gameplay packets against the old visible set and
        // only then emits the leave burst for objects that fell out of view.
        // Keeping these packets deferred preserves cast/death ordering at a
        // fog edge (the old object can still receive its final event).
        foreach (var observer in active)
            foreach (var packet in _deferredLeaves[observer])
                Send(observer, packet);

        // Batch 847: the seats' views alone decide whether a unit is on the wire. The spectator's view knows every unit of both teams, so
        // counting it would change what gameplay queues for the players of a game with a bot team (Created steers a script's cast through a
        // temporary caster, BbChampionModule, and the status pushes); a recording never changes the game its players get.
        var seats = active.Where(observer => !observer.Spectator).ToArray();
        // A post-spawn replay observer deliberately keeps the
        // authoritative entity visibility flag from its capture. It
        // still receives queued packets through Route, but must not
        // turn an offline command corpus into a synthetic world
        // visibility mutation merely because it was attached for
        // packet capture.
        if (!seats.All(observer => observer.View.VisibilityRefreshSuppressed))
        {
            foreach (var entity in World.Entities.Values)
            {
                if (entity.Placemarker && !entity.Announced) continue;
                var (created, visible) = (false, false);
                foreach (var seat in seats)
                {
                    created |= seat.View.Known.Contains(entity.NetId);
                    visible |= seat.View.Visible.Contains(entity.NetId);
                    if (created && visible) break;
                }
                if (created && entity.Waypoints.Count > 0 && RouteDrift is { } drift && !drift.Follows(entity))
                {
                    drift.Follow(entity);
                    CreatedWithRoute?.Invoke(entity);
                }
                entity.Created = created;
                entity.Visible = visible;
            }
        }
        _pending.Clear();
        _sentToOwner.Clear();
        _buffPartners.Clear();
        _queuedTemplateIds.Clear();
        _freshReplication.Clear();
        _freshTargetability.Clear();
        _preparedShrines.Clear();
        // The spring is one flush's news: a trap sprung in this step is shown by this flush only (RefreshObserver), and its flag ends with it.
        foreach (var entity in World.Entities.Values) entity.SprungThisFlush = false;
        _springRevealed.Clear();
        foreach (var observer in active) observer.Transport.Flushed();
        try { AfterVisibilityFlush?.Invoke(); }
        catch { /* diagnostics never affect observer delivery */ }
    }

    private void Route(
        ReplicationMessage message,
        ReplicationObserver observer,
        TeamVisibilityState teamState,
        IReadOnlySet<uint> oldVisible)
    {
        // NOT RETAIL (Amber Classic, garbage collection, 20 December 2026): the union of the two sets is read in place instead of copied for
        // every message and every observer (a cloud bench of a v1 game: 5 % of the allocations). Route only asks Contains, and nothing it
        // calls changes the view's Visible set (the shrines change it before the messages are routed).
        var routeVisible = new UnionSet(oldVisible, observer.View.Visible);
        switch (message)
        {
            case CharacterDataReplicationMessage model:
                // ChangeCharacterData (0x9F, BBPushCharacterData) and the 0x6A pops (BBPopCharacterData,
                // BBPopAllCharacterData) are PolicyBroadcast (batch 329, see CanRoute); their handlers (the stack's Push,
                // PopAll) test no visibility, so a client that holds the unit gets them in fog too.
                if (observer.View.Known.Contains(model.Actor))
                    SendCharacterData(observer, model);
                break;
            case PacketReplicationMessage packet:
                if (packet.ObserverId is ulong observerId && observer.ObserverId != observerId)
                    break;
                if (_sentToOwner.Count != 0 && _sentToOwner.TryGetValue(packet, out var owner) && ReferenceEquals(owner, observer))
                    break;
                // Creation, visibility, and terrain packets are reconstructed
                // by RefreshObserver for each recipient.  The source flush
                // drops these queued packets so a spawn/reveal generated by a
                // gameplay action cannot be duplicated or leak to a viewer
                // that did not see the action.
                if (IsRefreshRebuilt(packet.Packet) ||
                    IsSupersededByFreshReplication(packet.Packet, observer))
                    break;
                // 1.0.0.150 ChangeMissileTarget: only a client that holds the missile has its handler (registered under the missile's net id,
                // as LineMissileHitList's below).
                if (packet.Packet.Plaintext.Span[0] == SpellPackets.ChangeMissileTargetOpcode)
                {
                    if (observer.View.Effects.Contains(System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(packet.Packet.Plaintext.Span[1..])))
                        Send(observer, packet.Packet);
                    break;
                }
                // The reveal already sent the remaining forced segment. A
                // queued original-start dash or fear waypoint would rewind it.
                if (packet.Packet.Plaintext.Span[0] is VisionPackets.DashOpcode or VisionPackets.WaypointListOpcode &&
                    packet.Packet.EntityReferences.Any(reference =>
                        _forcedMoveReanchors.Contains((observer, reference.NetId))))
                    break;
                // The reveal already sent this lane minion's live route; a queued route repeats it.
                if (packet.Packet.Plaintext.Span[0] == VisionPackets.WaypointListOpcode &&
                    packet.Packet.EntityReferences.Any(reference =>
                        _revealedMinionRoutes.Contains((observer, reference.NetId))))
                    break;
                if (IsOwnerClientOnly(packet.Packet) && !IsOwnerClient(observer, packet.Packet.Plaintext.Span))
                    break;
                if (CanRoute(packet.Packet, observer.View, routeVisible, packet.Global))
                {
                    if (_buffPartners.TryGetValue(packet, out var buffPair) &&
                        CoalescesBuffPair(packet, buffPair, routeVisible, observer))
                        break;
                    if (packet.Packet.Plaintext.Span[0] == VisionPackets.DashOpcode &&
                        packet.Packet.EntityReferences.FirstOrDefault() is { NetId: var actorId } &&
                        World.Get(actorId) is { ForcedMove: { Effect: "BlindMonkQTwoDash",
                            Completed: false, FollowNetId: uint targetId } } actor)
                    {
                        // A target retained only in Known has a stale native
                        // position. Never route its follow id through fog.
                        var followVisible = observer.View.Visible.Contains(targetId);
                        if (followVisible)
                            Send(observer, packet.Packet);
                        else
                            SendAll(observer, Services.BuildWaypointReanchor(actor, observer));
                        _leeDashSent[(observer, actorId)] = followVisible;
                    }
                    // Batch 931 (Reconstruction; the players' "sounds heard from anywhere"): a swing reaches a client that sees the attacked unit but not
                    // the attacker (CanRoute: either reference seen), and that client starts the shot, and its launch sounds (OnMissileCast and
                    // OnMissileLaunch, which play at the missile whatever the fog), from wherever it last held the attacker. The attack reveal comes at the
                    // server's cast frame, one step after the client's own. Such a client gets BasicAttackPos (0x1D) instead, whose handler first
                    // puts the attacker at the packet's point (CombatPackets.BasicAttackAt). Which clients retail sent a swing to is server code.
                    // Patch 150 (AttackWire150): the first attack of a sequence a client gets is a BasicAttackPos (0x1D) at the attacker's
                    // position, the further ones of a hero or turret a BasicAttack (0x0D); a minion's, monster's or pet's further attacks are
                    // not sent, its client repeats the attack itself. Riot's 1.0.0.150 server, replays 14aa14e8, 5f6e5c45, 97b41d48.
                    else if (packet.Packet.Plaintext.Span[0] == CombatPackets.BasicAttackOpcode && packet.Packet.Plaintext.Length == 15 &&
                             AttackWire150.MetaOf(packet.Packet) is { } attack && World.Get(attack.Attacker) is { } swinging)
                    {
                        var key = (observer, attack.Attacker);
                        var continues = routeVisible.Contains(attack.Attacker) &&
                                        _attackSequences.TryGetValue(key, out var sequence) && sequence == attack.Sequence;
                        _attackSequences[key] = attack.Sequence;
                        if (!continues) Send(observer, CombatPackets.BasicAttackAt(packet.Packet, swinging.Position));
                        else if (!attack.Repeats) Send(observer, packet.Packet);
                    }
                    else if (packet.Packet.Plaintext.Span[0] == CombatPackets.BasicAttackOpcode && packet.Packet.Plaintext.Length == 15 &&
                             packet.Packet.EntityReferences.FirstOrDefault() is { NetId: var attackerId } && !routeVisible.Contains(attackerId) &&
                             World.Get(attackerId) is { } attacker)
                        Send(observer, CombatPackets.BasicAttackAt(packet.Packet, attacker.Position));
                    else
                    {
                        if (LapsedCopyRemove(observer.View, packet.Packet) is { } lapsed) Send(observer, lapsed);
                        Send(observer, AsHeldBuffUpdate(observer.View, packet.Packet));
                    }
                    MarkCreated(observer.View, packet.Packet);
                }
                break;
            case SpellCastReplicationMessage cast:
                if (!observer.View.Known.Contains(cast.CasterNetId)) break;
                // Reconstruction (batch 393, owner findings 16, 58, 84): the caster's own client takes the child's missile as the 0x41 alone. Its view
                // stays untracked, so the missile's first RefreshOnly packet below creates the object there; the other views keep the cast answer.
                if (cast.MissileOnlyForCaster && observer.HeroNetId == cast.CasterNetId)
                {
                    // Reconstruction (batch 394, owner finding 84): a cast with no missile (MissileNetId 0, CastType 0) has no 0x41 of its own, so the
                    // caster's own client takes the cast as that 0x41 with no missile: the blob is the cast info and the client runs the spell from it
                    // alone. A missile cast's 0x41 comes from its missile's own replication, so nothing is sent here for it.
                    if (cast.Info.MissileNetId == 0)
                        Send(observer, SpellPackets.MissileReplication(cast.CasterNetId, cast.Info.LaunchPosition, cast.Info.LaunchPosition, default,
                            default, cast.Info.LaunchPosition, cast.Info.TargetPositionEnd, cast.Info.TargetPosition, 0f, 0f, 0,
                            cast.Info with { Targets = FilterSpellTargets(cast.Info.Targets, observer.View.Known) }));
                    break;
                }
                var castTargets = FilterSpellTargets(cast.Info.Targets, observer.View.Known);
                // A cast flagged as an auto attack (a script's chain attack) stands for a 0x0D, whose delivery needs the attacked unit
                // known: the chain missile of a view that never learned of it would have no target.
                if ((cast.Info.Flags & 1) != 0 && castTargets.Count != cast.Info.Targets.Count) break;
                if (!routeVisible.Contains(cast.CasterNetId) &&
                    !castTargets.Any(target => routeVisible.Contains(target.NetId)))
                    break;
                // Batch 582: an Instacast missile child's view takes the creation 0x41 alone (SpellCastReplicationMessage.MissileOnly).
                if (cast.MissileOnly)
                {
                    TrackMissile(observer.View, cast.Info.MissileNetId);
                    break;
                }
                Send(observer, SpellPackets.CastSpellAnswer(
                    cast.CasterNetId, cast.Info with { Targets = castTargets }, cast.PositionSyncId));
                TrackMissile(observer.View, cast.Info.MissileNetId);
                break;
            case MissileReplicationMessage missile:
                NoteMissile(missile.Info.MissileNetId);
                var projection = missile.CasterProjection;
                if (projection is { } projectedCaster)
                {
                    if (projectedCaster.NetId != missile.CasterNetId ||
                        projectedCaster.NetId != missile.Info.CasterNetId)
                        break;
                }
                else if (!observer.View.Known.Contains(missile.CasterNetId)) break;
                if (missile.RefreshOnly && missile.Info.MissileNetId != 0 &&
                    observer.View.Effects.Contains(missile.Info.MissileNetId))
                    break;
                // Batch 177 part 2: an Instacast flight's creation goes only to the views its cast answer reached (the cast was their launch);
                // a view that missed the cast is served by the refresh branch below at the live position.
                if (missile.NeedsCastAnnouncement && !observer.View.Effects.Contains(missile.Info.MissileNetId))
                    break;
                var missileTargets = FilterSpellTargets(missile.Info.Targets, observer.View.Known);
                // A homing missile cannot be constructed without its target.
                // Wait for that actor's normal template instead of erasing it.
                if (missileTargets.Count != missile.Info.Targets.Count)
                    break;
                // Reconstruction (batch 719): a refresh reaches a view that missed the cast by sight of the missile's point, but the caster's own view
                // takes its child missile's first refresh in place of the cast answer (batch 393, above), and that answer reaches every view that sees
                // the caster, his own always. By sight, a blade whose refresh points lay behind a wall or in brush never reached its caster (Talon's
                // Rake cast over a river-bank wall: his client built 1 of the 3 blades the ally and the enemy built from the answer), so the
                // caster's own view takes the creation's rule below.
                if (missile.RefreshOnly && observer.HeroNetId != missile.CasterNetId)
                {
                    var point = new Position2(missile.Position.X, missile.Position.Z);
                    if (!VisibilityRules.ProvidersReveal(Environment, teamState.Providers, point))
                        break;
                }
                else if (!routeVisible.Contains(projection?.OwnerNetId ?? missile.CasterNetId) &&
                         !missileTargets.Any(target => routeVisible.Contains(target.NetId)) &&
                         !VisibilityRules.ProvidersReveal(Environment, teamState.Providers,
                             new Position2(missile.Position.X, missile.Position.Z)))
                    break;
                if (projection is { } caster && !observer.View.Known.Contains(caster.NetId))
                    CreateProjectedCaster(observer, caster, missile.Info);
                Send(observer, SpellPackets.MissileReplication(
                    missile.CasterNetId,
                    missile.Position,
                    missile.CasterPosition,
                    missile.Direction,
                    missile.Velocity,
                    missile.StartPoint,
                    missile.EndPoint,
                    missile.UnitPosition,
                    missile.Speed,
                    missile.LifePercentage,
                    missile.Bounced,
                    missile.Info with { Targets = missileTargets }));
                TrackMissile(observer.View, missile.Info.MissileNetId);
                if (missile.RefreshOnly && missile.Info.MissileNetId != 0)
                    observer.View.LateCopies.Add(missile.Info.MissileNetId);
                break;
            case ChainMissileSyncReplicationMessage chain:
                {
                    // The client's missile registers for packets from its own net ID, so only a view that was told of the missile
                    // (the cast or the missile replication, TrackMissile) can use the list. Batch 938: a hop this view never learned of keeps
                    // its slot as 0. The client's handler (byte-identical) maps each net ID through its
                    // net-ID map, which answers 0 for an unknown one, so 0 is the client's own "no unit". The list used to be compacted
                    // instead, which moved every later hop one slot up, so that view drew the orb onto the wrong units. A 0 slot ends that
                    // view's drawing there (the missile's update ends at an empty slot). The server's own trailing 0s (a chain replanned
                    // shorter, BbSpellProjectile) clear the client's stale slots the same way. Reconstruction: how the retail server filters its
                    // hop list per client is not in the client.
                    // A chain attack's missile came with the 0x0D (CanRoute's rule: the attacker and the attacked unit known, one seen).
                    var holdsMissile = chain.Attack
                        ? chain.Targets.Count > 0 && observer.View.Known.Contains(chain.OwnerNetId) &&
                          observer.View.Known.Contains(chain.Targets[0]) &&
                          (routeVisible.Contains(chain.OwnerNetId) || routeVisible.Contains(chain.Targets[0]))
                        : observer.View.Effects.Contains(chain.MissileNetId);
                    if (!holdsMissile) break;
                    var hops = chain.Targets.Select(id => observer.View.Known.Contains(id) ? id : 0u).ToArray();
                    if (hops.All(id => id == 0)) break;
                    Send(observer, SpellPackets.ChainMissileSync(chain.MissileNetId, chain.OwnerNetId, hops));
                    break;
                }
            case LineMissileHitListReplicationMessage hitList:
                {
                    // Batch 591: only a client that holds the missile has the handler (registered under the missile's net ID); an
                    // unknown unit in the list would run the hit pass on no unit, so the list is cut to the units this view knows.
                    var holdsLine = hitList.AttackerNetId != 0
                        ? observer.View.Known.Contains(hitList.AttackerNetId) && observer.View.Known.Contains(hitList.AttackTargetNetId) &&
                          (routeVisible.Contains(hitList.AttackerNetId) || routeVisible.Contains(hitList.AttackTargetNetId))
                        : observer.View.Effects.Contains(hitList.MissileNetId);
                    if (!holdsLine) break;
                    var hits = hitList.Targets.Where(observer.View.Known.Contains).ToArray();
                    if (hits.Length > 0) Send(observer, SpellPackets.LineMissileHitList(hitList.MissileNetId, hits));
                    break;
                }
            case TemporaryCasterRetirementMessage retirement:
                if (!observer.View.Known.Remove(retirement.NetId)) break;
                Send(observer, CombatPackets.NpcDie(retirement.NetId, retirement.NetId));
                observer.View.Visible.Remove(retirement.NetId);
                foreach (var buff in observer.View.Buffs.Keys.Where(buff => buff.Actor == retirement.NetId).ToArray())
                    observer.View.Buffs.Remove(buff);
                break;
            case EffectCreateReplicationMessage effect:
                // A first-sight snapshot may already have restored this persistent
                // effect earlier in the same flush. Never create its native ID twice.
                if (effect.EffectNetId != 0 && observer.View.Effects.Contains(effect.EffectNetId)) break;
                if (CanRouteEffectCreate(effect, observer, teamState, routeVisible))
                {
                    // Batch 847: the spectator takes the allied variant of either team's effect. Reconstruction: which variant retail's
                    // spectator stream carried is not recovered (the replay client has no local team).
                    var enemy = effect.EnemyPacket is not null && !(effect.AlliedTeam is Team allied && observer.Allied(allied));
                    var effectPacket = effect.LivePacket?.Invoke(enemy) ??
                        (enemy ? effect.EnemyPacket! : effect.Packet);
                    // Batch 802: an effect at its point aimed at a unit this client never held (a stealthed trap) names no target here.
                    if (effectPacket.EntityReferences.Any(reference => reference.Role == LeaguePacketEntityRole.Target &&
                            reference.NetId != 0 && !observer.View.Known.Contains(reference.NetId)))
                        effectPacket = FxPackets.WithoutTarget(effectPacket);
                    Send(observer, effectPacket);
                    MarkCreated(observer.View, effectPacket);
                    if (effect.EffectNetId != 0)
                    {
                        observer.View.Known.Add(effect.EffectNetId);
                        observer.View.Effects.Add(effect.EffectNetId);
                    }
                }
                break;
            case EffectDestroyReplicationMessage destroy:
                if (observer.View.Effects.Remove(destroy.EffectNetId))
                {
                    var lateCopy = observer.View.LateCopies.Remove(destroy.EffectNetId);
                    // Cast-created homing missiles already retire on native
                    // impact, and a persistent effect its script never removed
                    // runs out on the clock of the client that saw it created.
                    // Only late copies need the destroy; every view still drops
                    // bookkeeping.
                    if (!destroy.LateCopiesOnly || lateCopy)
                        Send(observer, KillForView(observer.View, destroy.Packet));
                    observer.View.Known.Remove(destroy.EffectNetId);
                }
                break;
        }
    }

    /// <summary>
    /// 1.0.0.150: the FXKill carries the effect's bound unit in its header (ProtocolSpellEffectSink._binds, as Riot's server). A client that
    /// does not hold that unit gets the header at 0, the form every kill had before, so the kill never names a unit unknown to the client.
    /// </summary>
    private static PlaintextPacket KillForView(ReplicationView view, PlaintextPacket packet)
    {
        var bytes = packet.Plaintext.Span;
        if (bytes.Length != 9 || bytes[0] != FxPackets.KillOpcode) return packet;
        var header = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]);
        return header == 0 || view.KnowsUnit(header) ? packet
            : FxPackets.Kill(System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(bytes[5..]));
    }

    private sealed record TeamVisibilityState(
        IReadOnlyList<VisionProvider> Providers,
        HashSet<uint> Raw,
        HashSet<uint> VisibleBalls);
}

/// <summary>
/// NOT RETAIL (Amber Classic, garbage collection): the union of two sets, read in place (ReplicationDelivery.Route). Contains reads both;
/// any other member copies the union once.
/// </summary>
internal sealed class UnionSet(IReadOnlySet<uint> first, IReadOnlySet<uint> second) : IReadOnlySet<uint>
{
    private HashSet<uint>? _copy;

    private HashSet<uint> Copy()
    {
        if (_copy is not null) return _copy;
        var copy = new HashSet<uint>(first);
        copy.UnionWith(second);
        return _copy = copy;
    }

    public bool Contains(uint item) => first.Contains(item) || second.Contains(item);
    public int Count => Copy().Count;
    public IEnumerator<uint> GetEnumerator() => Copy().GetEnumerator();
    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    public bool IsProperSubsetOf(IEnumerable<uint> other) => Copy().IsProperSubsetOf(other);
    public bool IsProperSupersetOf(IEnumerable<uint> other) => Copy().IsProperSupersetOf(other);
    public bool IsSubsetOf(IEnumerable<uint> other) => Copy().IsSubsetOf(other);
    public bool IsSupersetOf(IEnumerable<uint> other) => Copy().IsSupersetOf(other);
    public bool Overlaps(IEnumerable<uint> other) => Copy().Overlaps(other);
    public bool SetEquals(IEnumerable<uint> other) => Copy().SetEquals(other);
}

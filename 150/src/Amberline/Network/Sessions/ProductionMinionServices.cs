using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;
using Amberline.Simulation.Buffs;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Movement;
using Amberline.Simulation.Minions;
using Amberline.Simulation.Runtime;
using Amberline.Simulation.Spells;
using Amberline.Simulation.Spells.Bb;
using Amberline.Simulation.Spells.Champions;
using Amberline.Simulation.Stats;

namespace Amberline.Network.Sessions;

internal sealed class ProductionMinionCombatService : IMinionCombatService
{
    private readonly CombatService _combat;
    public ProductionMinionCombatService(CombatService combat) => _combat = combat;
    public bool IsTargetable(Entity target, Entity observer) => _combat.IsTargetable(target, observer);
    public bool IsInAttackRange(Entity attacker, Entity target) =>
        attacker.Alive && target.Alive && CombatService.InRange(attacker, target);
    public bool HasCommittedWindup(Entity attacker, Entity target) => _combat.HasCommittedWindup(attacker, target);
    public bool LastAutoAttackFinished(Entity attacker) => _combat.LastAutoAttackFinished(attacker);
    public void InterruptWindup(Entity attacker) => _combat.InterruptBasicAttack(attacker);
}

internal sealed class ProductionMinionPacketSink : IMinionPacketSink
{
    private readonly NavigationGrid _navigation;
    private readonly ReplicationDelivery _delivery;
    private readonly ReplicationSyncCounter _sync;
    private readonly FidelityTrace? _fidelityTrace;
    private readonly CollisionDiagnosticSink? _movementTrace;
    // Batch 225 follow-up: the world clock, the live minions (to sight their dashes) and the dash destination the packet announces
    // (the first-collision landing).
    private readonly Func<double>? _clock;
    private readonly Func<IEnumerable<Entity>>? _minions;
    public ProductionMinionPacketSink(NavigationGrid navigation,
        ReplicationDelivery delivery, ReplicationSyncCounter sync,
        FidelityTrace? fidelityTrace = null, CollisionDiagnosticSink? movementTrace = null,
        Func<double>? clock = null, Func<Entity, ForcedMoveState, Position2>? dashDestination = null,
        Func<IEnumerable<Entity>>? minions = null, Func<long>? routeSync = null)
    { _navigation = navigation; _delivery = delivery; _sync = sync;
      _fidelityTrace = fidelityTrace; _movementTrace = movementTrace; _clock = clock;
      _minions = minions; _routeSync = routeSync;
      // A Chaos lane minion's first route reaches its clients inside its creation: its 2 s refresh starts there, as an Order one's does.
      _delivery.CreatedWithRoute += minion => NoteRoute(minion, minion.Waypoints.Prepend(minion.Position).ToArray()); }

    public bool IsReferenceReady(Entity minion) => minion.Created;
    public bool TryGetClientPosition(Entity minion, out Position2 position)
    { position = minion.Position; return minion.Created; }
    public void SendCreate(Entity minion) => _delivery.Enqueue(SpawnPackets.SpawnMinion(
        new SpawnMinionSnapshot(minion.NetId, SessionSpawnService.MapNetNodeId,
            minion.Position, TeamMapping.ToNative(minion.Team), minion.Name, minion.Name, SkinId: minion.SkinId),
        _navigation.HeightAt(minion.Position)));
    public void SendVisibility(Entity minion) => _delivery.Enqueue(
        VisionPackets.EnterVisibilityClient(minion.NetId, minion.Name, minion.SkinId,
            (float)minion.MaxHealth, (float)minion.Health, minion.Position,
            minion.Facing, isHero: false));
    public void SendStats(Entity minion)
    {
        var combat = CharacterState.ScriptedCombatOf(minion, minion.Kind is EntityKind.ShacoBox or EntityKind.NidaleeTrap ? 0u : 7u);
        _delivery.Enqueue(CombatPackets.MinionStats(
            minion.NetId, new MinionStatsSnapshot((float)minion.MaxHealth, (float)minion.AttackDamage,
                (float)minion.Speed, (float)minion.Armor, (float)minion.SpellBlock,
                (float)minion.AttackSpeedMod, (float)minion.HealthRegen,
                ActionState: combat.ActionState, MagicImmune: combat.MagicImmune,
                Invulnerable: combat.Invulnerable,
                // Batch 701: the maximum and the current health each in its own slot (this block wrote the current health into both).
                CurrentHp: (float)Math.Min(minion.Health, minion.MaxHealth)), _sync.Next(minion.NetId)));
        // Patch 132: IsTargetable and IsTargetableToTeam left the minion block (CombatPackets.UnitTargetableStatus).
        _delivery.Enqueue(CombatPackets.UnitTargetableStatus(minion, combat.Targetable != 0));
    }
    // Reconstruction: retail server waypoint scheduling is unknown. We queue per-entity
    // reliable waypoint packets and flush them with the 30 Hz simulation/visibility
    // phase; NPC movement itself advances at 100 ms.
    public void SendWaypoints(Entity minion, IReadOnlyList<Position2> waypoints,
        long syncId, string reason)
    {
        // Batch 900 (owner, 19 November 2026: feared units are "barely moving at all"): a fear wander is no dash. MovementSystem.StartFearWander
        // starts the Fear move and publishes its segment as an ordinary route (0xC2), which the client walks; held here like an order inside a
        // dash (batch 225), every wander of a lane minion waited for its own move to end, so its client saw the minion stand for the whole fear
        // and jump at its end. A route replaces a route, so the wander goes now.
        if (minion.ForcedMove is { Effect: "Fear" })
        {
            // An order held before the fear (a dash's) is older than the wander and must not flush in the middle of it.
            _held.RemoveAll(order => ReferenceEquals(order.Minion, minion));
            SendNow(minion, waypoints, syncId, reason);
            return;
        }
        if (minion.ForcedMove is { Completed: false })
        {
            HoldOrder(minion, waypoints, syncId, reason);
            return;
        }
        // A completed move whose dash still runs on the wire (batch 225 follow-up): the order waits for the wire end.
        if (_clock is not null && _clock() + 1e-9 < WireEndOf(minion))
        {
            HoldOrder(minion, waypoints, syncId, reason);
            return;
        }
        // While the match makes up for a pause (ReplicationDelivery.CatchingUp), a new march waits for the steps still owed and then starts
        // where the minion stands. The clients never stopped walking: sent now, it would put the minion back by the time the match is late,
        // and the next route would put it forward again. A stop goes at once, waiting would only take the clients farther past it.
        if (_delivery.CatchingUp && waypoints.Count > 1)
        {
            HoldOrder(minion, waypoints, syncId, reason, late: true);
            return;
        }
        _held.RemoveAll(order => ReferenceEquals(order.Minion, minion));
        SendNow(minion, waypoints, syncId, reason);
    }

    private void SendNow(Entity minion, IReadOnlyList<Position2> waypoints, long syncId, string reason)
    {
        NoteRoute(minion, waypoints);
        _delivery.Enqueue(VisionPackets.WaypointList(
            minion.NetId, waypoints, checked((uint)syncId)));
        _fidelityTrace?.NoteOrder(minion.NetId, "waypoint",
            reason == "wave-spawn" ? "reveal-anchor" : reason, syncId, waypoints);
        _movementTrace?.NoteWaypointIntent(minion.NetId, reason, syncId, waypoints);
    }
    // Reconstruction (batch 211 follow-up): the stock client replaces a dash with the first 0xC1 it receives (PacketStreamChecker rule 7;
    // real-client captures of 17 October 2026), so an order issued while the minion's own forced move runs waits for the move's wire end.
    // The AI decides on the script's schedule (OnCanMove at the status end); only the packet waits, and the route starts where the dash lands.
    private readonly List<HeldOrder> _held = new();
    private sealed record HeldOrder(Entity Minion, Position2[] Waypoints, long SyncId, string Reason, bool Late);
    // Batch 225 follow-up (batch 211's rule): the stock client replaces a dash with the first 0xC1 it receives, and the dash ends
    // at its wire end, the start plus the announced path's length over the speed. The server can complete a move a few
    // milliseconds before that, so an order waits for the later of the completion and the wire end. The wire end is sighted
    // while a dash runs (FlushHeldOrders runs at the top of each minion tick, before the AI): a straight dash from the current
    // position ends at the same time as the packet's, so the wire time left is the distance to the destination over the speed.
    private readonly Dictionary<uint, double> _wireEnds = new();

    private void SightDashes()
    {
        if (_minions is null || _clock is null) return;
        var now = _clock();
        foreach (var minion in _minions())
        {
            var move = minion.ForcedMove;
            if (!minion.Alive || move is not { Completed: false } || move.Effect != "Fear" || !(move.Speed > 0.0)) continue;
            var destination = move.Destination;
            var dx = destination.X - minion.Position.X;
            var dz = destination.Z - minion.Position.Z;
            _wireEnds[minion.NetId] = now + Math.Sqrt(dx * dx + dz * dz) / move.Speed;
        }
    }

    private double WireEndOf(Entity minion) =>
        _wireEnds.TryGetValue(minion.NetId, out var end) ? end : double.NegativeInfinity;

    private void HoldOrder(Entity minion, IReadOnlyList<Position2> waypoints, long syncId, string reason, bool late = false)
    {
        _held.RemoveAll(order => ReferenceEquals(order.Minion, minion));
        _held.Add(new HeldOrder(minion, waypoints.ToArray(), syncId, reason, late));
    }

    public void FlushHeldOrders()
    {
        SightDashes();
        RefreshLaneRoutes();
        if (_held.Count == 0) return;
        var now = _clock?.Invoke() ?? double.PositiveInfinity;
        var due = new List<HeldOrder>();
        _held.RemoveAll(order =>
        {
            if (order.Minion.Alive && order.Minion.ForcedMove is { Completed: false }) return false;
            if (order.Minion.Alive && now + 1e-9 < WireEndOf(order.Minion)) return false;
            if (order.Minion.Alive && order.Late && _delivery.CatchingUp) return false;
            due.Add(order);
            return true;
        });
        foreach (var order in due)
        {
            if (!order.Minion.Alive) continue;
            // The minion walked a late march while it was held: what is left of it goes out.
            var route = order.Late ? order.Minion.Waypoints.Prepend(order.Minion.Position).ToArray() : order.Waypoints.ToArray();
            if (route.Length > 0) route[0] = order.Minion.Position;
            SendNow(order.Minion, route, order.SyncId, order.Reason);
        }
    }

    // 1.0.0.150: Riot's server sent a marching lane minion its route again, to the same destination from where it stood, when the last
    // route it had sent that minion was 2 s old and the minion still walked it. LoLReplay player replay 5f6e (30 October 2012): of 28 997
    // pairs of consecutive WaypointGroup entries of a lane minion, 4 874 keep the destination, most of them 2.0 s apart (1 804; then
    // 0.5 s 856, 2.5 s 318, 1.5 s 250, the AI's half-second steps); the repeat starts at the minion and holds the rest of the route.
    // Our minion AI (host/, shared with the 132 server) sends a route only when it decides one, so the repeat is made here.
    private const double LaneRouteRefreshSeconds = 2.0;
    private readonly Func<long>? _routeSync;
    private readonly Dictionary<uint, (Entity Minion, double At, Position2 Destination)> _laneRoutes = new();

    /// <summary>Lane routes sent again because they were 2 s old (diagnostics).</summary>
    public long RefreshedLaneRoutes { get; private set; }

    private void NoteRoute(Entity minion, IReadOnlyList<Position2> waypoints)
    {
        if (minion.Kind != EntityKind.Minion || _clock is null || _routeSync is null) return;
        if (waypoints.Count < 2) _laneRoutes.Remove(minion.NetId);
        else _laneRoutes[minion.NetId] = (minion, _clock(), waypoints[^1]);
    }

    private void RefreshLaneRoutes()
    {
        // A repeat tells the clients nothing new; sent while the match makes up for a pause it would only pull the minion back, then
        // forward again at the next one (800 ms late: 260 units). It goes out once the match has caught up.
        if (_clock is null || _routeSync is null || _laneRoutes.Count == 0 || _delivery.CatchingUp) return;
        var now = _clock();
        List<Entity>? due = null;
        List<uint>? gone = null;
        foreach (var (netId, (minion, at, destination)) in _laneRoutes)
        {
            if (!minion.Alive || minion.Waypoints.Count == 0 || !SamePoint(minion.Waypoints[^1], destination))
            {
                (gone ??= new()).Add(netId);
                continue;
            }
            if (now + 1e-9 < at + LaneRouteRefreshSeconds || minion.ForcedMove is not null || !minion.Created ||
                _held.Any(order => ReferenceEquals(order.Minion, minion))) continue;
            (due ??= new()).Add(minion);
        }
        if (gone is not null) foreach (var netId in gone) _laneRoutes.Remove(netId);
        if (due is null) return;
        foreach (var minion in due)
        {
            var route = new List<Position2>(minion.Waypoints.Count + 1) { minion.Position };
            route.AddRange(minion.Waypoints);
            SendNow(minion, route, _routeSync(), "lane-route-refresh");
            RefreshedLaneRoutes++;
        }
    }

    private static bool SamePoint(Position2 a, Position2 b) =>
        Math.Abs(a.X - b.X) <= 2.0 && Math.Abs(a.Z - b.Z) <= 2.0;

    public void SendStop(Entity minion, long syncId, string reason) => SendWaypoints(
        minion, [minion.Position], syncId, reason);
    // Reconstruction: the retail server's stop-attack flags per STOPREASON are unknown (native TurnOffAutoAttack); CombatPackets.StopAttack
    // decides whether and with which flags, from what the server did with the hit.
    public void SendStopAttack(Entity minion, string reason)
    {
        // Patch 150: TurnOffAutoAttack(STOPREASON_MOVING) is Riot's 0x02, the stop to walk (CombatPackets.StopAttack).
        if (CombatPackets.StopAttack(minion, moving: reason == "moving") is not { } packet || !IsReferenceReady(minion)) return;
        _delivery.Enqueue(packet);
        _fidelityTrace?.NoteOrder(minion.NetId, "stop-attack", $"{reason} 0x{packet.Plaintext.Span[5]:X2}", 0, [minion.Position]);
    }
}

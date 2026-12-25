using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Network.Replication;

/// <summary>
/// 1.0.0.150: keeps the clients' drawing of every walking unit near where the server has it, by sending the unit's route again (re-anchored
/// where the unit stands) once the two are more than <see cref="ResyncDistance"/> apart.
/// <para>
/// Why: the client never re-plans a route. It walks the points it was sent at the unit's replicated speed, and when the next route comes it puts
/// the unit at that route's first point at once (RiotZed brain/claims client.movement.point0-snap, decompiled 4.17 client; the 150 path set
/// 0x853b10 calls the same ClientFollowServerPath shape). The model then glides to the new spot at up to 2.25 times its speed, or snaps when the gap
/// is large (client.movement.deadrecon-visual-chase): what players call units that float, then teleport. Our server's walk leaves the announced
/// points whenever collision holds or pushes a unit, or the unit stops for an attack without a stop being sent, and nothing told the clients until
/// the unit's next order. Measured with the receiver reconstruction (snaps.py, 20 December 2026), on a headless Summoner's Rift of 10 bots,
/// 12 minutes, exehost: corrections of 100 units or more 0.83 a minute for walking heroes and 15 a minute for minions, against 0.29 and 9.2 in
/// Riot's 1.0.0.150 spectator replay 97b41d48.
/// </para>
/// <para>
/// Riot's rule for these re-anchors is not known (RiotZed server.movement.walk-resync: Riot's land within a few units of the walk, so a re-send on
/// small divergence or on a timer). The 40 units are RiotZed's stand-in, an invention there too; it took their hero corrections of 100 units or
/// more from 4.6 a minute to 0. A unit the server holds still while the clients walk it gets a stop at its spot; one the server walks while the
/// clients hold it still gets its route.
/// </para>
/// <para>NOT RETAIL in its exact form (Reconstruction). <c>AMBERLINE_ROUTE_RESYNC=0</c> in the server's environment turns it off.</para>
/// </summary>
public sealed class RouteDrift
{
    /// <summary>Server position farther than this from the clients' drawing re-sends the route.</summary>
    public const double ResyncDistance = 40.0;

    /// <summary>No re-send sooner than this after the unit's last route (a unit pushed every step would otherwise get one every step).</summary>
    public const double MinimumInterval = 0.1;

    /// <summary>The 1.0.0.150 client walks a lane minion in steps of this length (0x4025d0), as the server's movement does.</summary>
    private const double MinionStepSeconds = 0.1;

    private readonly WorldState _world;
    private readonly Action<Entity, IReadOnlyList<Position2>> _send;
    private readonly Dictionary<uint, Drawn> _drawn = new();
    private readonly List<uint> _gone = new();
    private readonly List<Entity> _due = new();
    private double _lateness;

    public RouteDrift(WorldState world, Action<Entity, IReadOnlyList<Position2>> send)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _send = send ?? throw new ArgumentNullException(nameof(send));
    }

    public bool Enabled { get; set; } = Environment.GetEnvironmentVariable("AMBERLINE_ROUTE_RESYNC") != "0";

    /// <summary>Routes sent again because the server had left the clients' drawing (diagnostics, server.health).</summary>
    public static long Resyncs => Interlocked.Read(ref _resyncs);

    /// <summary>Of those, the largest gap (units) and the count of gaps of 100 units or more found before the re-send.</summary>
    public static long LargeGaps => Interlocked.Read(ref _largeGaps);

    private static long _resyncs, _largeGaps;

    /// <summary>
    /// Notes a movement packet the gameplay queued for every client: a route (132 WaypointList, float points), a teleport (the group, read
    /// from the unit at the next step) or a dash (the unit is not followed until its forced move ends).
    /// </summary>
    public void Note(PlaintextPacket packet)
    {
        var bytes = packet.Plaintext.Span;
        if (bytes.Length < 5) return;
        switch (bytes[0])
        {
            case VisionPackets.WaypointListOpcode when bytes.Length >= 17 && (bytes.Length - 9) % 8 == 0:
            {
                var netId = BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]);
                var count = (bytes.Length - 9) / 8;
                var points = new Position2[count];
                for (var index = 0; index < count; index++)
                    points[index] = new Position2(BinaryPrimitives.ReadSingleLittleEndian(bytes[(9 + 8 * index)..]),
                        BinaryPrimitives.ReadSingleLittleEndian(bytes[(13 + 8 * index)..]));
                Set(netId, points);
                break;
            }
            case VisionPackets.TeleportOpcode or VisionPackets.DashOpcode:
                foreach (var reference in packet.EntityReferences)
                    _drawn[reference.NetId] = Drawn.FromServer;
                break;
        }
    }

    private void Set(uint netId, Position2[] points)
    {
        if (!_drawn.TryGetValue(netId, out var drawn) || drawn.Points is null) drawn = new Drawn();
        drawn.Points = points;
        drawn.Restart();
        drawn.Since = 0.0;
        _drawn[netId] = drawn;
    }

    /// <summary>Whether a movement packet of the unit was noted, or its creation (<see cref="Follow"/>).</summary>
    public bool Follows(Entity unit) => _drawn.ContainsKey(unit.NetId);

    /// <summary>
    /// The clients got the unit's live route inside the EnterVisibility that created it, without a route packet
    /// (<see cref="ReplicationDelivery.CreatedWithRoute"/>): their drawing starts where the server has the unit.
    /// </summary>
    public void Follow(Entity unit)
    {
        if (unit.ForcedMove is null) Set(unit.NetId, RouteOf(unit));
        else _drawn[unit.NetId] = Drawn.FromServer;
    }

    /// <summary>After a simulation step: advances every drawing by the unit's speed and re-sends the routes that drifted.</summary>
    /// <param name="dt">The step's length.</param>
    /// <param name="lateness">How far the match is behind the wall clock (<see cref="ReplicationDelivery.Lateness"/>). The clients walk in wall time: the
    /// drawings advance by the step plus what the debt grew by, or less what it shrank by. The match of 22 December 2026 (12.9 s late, then 1.5
    /// times too fast) moved every walking unit off its drawing without this seeing it.</param>
    /// <param name="late">The match is making up for a pause (<see cref="ReplicationDelivery.CatchingUp"/>): the drawings advance, the re-sends wait.</param>
    public void Step(double dt, double lateness = 0.0, bool late = false)
    {
        var walked = Math.Max(0.0, dt + lateness - _lateness);
        _lateness = lateness;
        if (!Enabled || _drawn.Count == 0) return;
        _gone.Clear();
        _due.Clear();
        foreach (var (netId, drawn) in _drawn)
        {
            if (!_world.Entities.TryGetValue(netId, out var unit) || !unit.Alive || !unit.Created)
            {
                _gone.Add(netId);
                continue;
            }
            if (drawn.Points is null)
            {
                // A teleport or a dash: the clients hold what the server sent; follow from the unit's own state once no forced move runs.
                if (unit.ForcedMove is not null) continue;
                drawn.Points = RouteOf(unit);
                drawn.Restart();
                drawn.Since = MinimumInterval;
                continue;
            }
            drawn.Since += walked;
            var speed = Math.Max(0.0, unit.Speed);
            var minion = unit.Kind == EntityKind.Minion;
            if (minion) drawn.WalkInSteps(speed, walked);
            else if (drawn.Points.Length > 1) drawn.Walked += speed * walked;
            // The server moves a minion every 0.1 s, so between two moves its position is up to 0.1 s old. Compared then, the drawing looks
            // ahead by that much, and a route sent then starts behind the clients' minion and pulls it back: wait for the next move.
            // A minion that has not moved for longer is held, and its position is exact.
            if (minion && !drawn.Moved(unit.Position, dt)) continue;
            if (late || unit.ForcedMove is not null || unit.ClientAttackArmed || drawn.Since < MinimumInterval) continue;
            if (Distance(At(unit, drawn), unit.Position) > ResyncDistance) _due.Add(unit);
        }
        foreach (var netId in _gone) _drawn.Remove(netId);
        foreach (var unit in _due)
        {
            var drawn = _drawn[unit.NetId];
            var gap = Distance(At(unit, drawn), unit.Position);
            if (gap >= 100.0) Interlocked.Increment(ref _largeGaps);
            Interlocked.Increment(ref _resyncs);
            // The route the unit walks now, from where it stands; a stop when the server holds it.
            _send(unit, RouteOf(unit));
        }
    }

    private static Position2 At(Entity unit, Drawn drawn) =>
        unit.Kind == EntityKind.Minion ? drawn.Stepped(unit.Speed) : Along(drawn.Points!, drawn.Walked);

    private static Position2[] RouteOf(Entity unit)
    {
        var route = new Position2[unit.Waypoints.Count + 1];
        route[0] = unit.Position;
        for (var index = 0; index < unit.Waypoints.Count; index++) route[index + 1] = unit.Waypoints[index];
        return route;
    }

    private static Position2 Along(Position2[] points, double distance)
    {
        for (var index = 0; index + 1 < points.Length; index++)
        {
            var from = points[index];
            var to = points[index + 1];
            var length = Distance(from, to);
            if (distance <= length)
                return length <= 0.0 ? to : new Position2(from.X + (to.X - from.X) * distance / length,
                    from.Z + (to.Z - from.Z) * distance / length);
            distance -= length;
        }
        return points[^1];
    }

    private static double Distance(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    private sealed class Drawn
    {
        /// <summary>A teleport or dash went out: the drawing is taken from the unit when its forced move ends.</summary>
        public static Drawn FromServer => new();

        public Position2[]? Points;
        public double Walked;
        public double Since;

        // A lane minion's drawing: the point the client's last whole step reached, the route point it heads for, and the time since that step.
        private Position2 _at;
        private int _next;
        private double _rest;
        private Position2? _seen;
        private double _still;

        public void Restart()
        {
            Walked = 0.0;
            _at = Points![0];
            _next = 1;
            _rest = 0.0;
        }

        public void WalkInSteps(double speed, double seconds)
        {
            _rest += seconds;
            while (_rest >= MinionStepSeconds - 1e-6)
            {
                (_at, _next) = ClientStep(Points!, _at, _next, speed * MinionStepSeconds);
                _rest = Math.Max(0.0, _rest - MinionStepSeconds);
            }
        }

        public Position2 Stepped(double speed) => ClientStep(Points!, _at, _next, Math.Max(0.0, speed) * _rest).At;

        /// <summary>Whether the server moved the unit in this step, or has held it for longer than one of its moves lasts.</summary>
        public bool Moved(Position2 position, double dt)
        {
            if (_seen is { } seen && seen == position)
            {
                _still += dt;
                return _still > MinionStepSeconds + 1e-6;
            }
            _seen = position;
            _still = 0.0;
            return true;
        }

        /// <summary>
        /// One step of the client's walk (0x8f2550): what is left past a route point is walked from the step's start towards the next one, so a
        /// minion loses 10 to 20 units at each bend. The server's movement runs the same code. Walked at constant speed instead, the drawing ran
        /// ahead at every bend, and the route went out again for a gap that was not there.
        /// </summary>
        private static (Position2 At, int Next) ClientStep(Position2[] points, Position2 at, int next, double distance)
        {
            for (; next < points.Length; next++)
            {
                double x = points[next].X - at.X, z = points[next].Z - at.Z;
                var length = Math.Sqrt(x * x + z * z);
                if (length > distance) return (new Position2(at.X + x * distance / length, at.Z + z * distance / length), next);
                distance -= length;
            }
            return (points[^1], next);
        }
    }
}

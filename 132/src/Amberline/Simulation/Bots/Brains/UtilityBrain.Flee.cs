// NOT SUNDIAL (Amber Classic). Where a hurt bot runs to when enemies stand on its way home.
using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// Owner, 19 December 2026 (Crystal Scar: Lee Sin, chased and low, turned back toward his base through the enemies on the way): "when low
/// they should try to get away anywhere, not just walk home". A retreat whose way home runs into enemy heroes (or an enemy turret) takes
/// the safest refuge instead: its fountain by a detour, one of its turrets or captured points, or healthy allied heroes. Danger is read on
/// a 150 grid within 2700: a cell an enemy hero reaches before it (or within its attack reach) costs up to 7 times a plain step, a cell in
/// an enemy turret's reach 7 times. Without a visible enemy hero within 1500, or with a clear way, nothing changes.
/// </summary>
public sealed partial class UtilityBrain
{
    private const double FleeCell = 150.0, FleeWindow = 2700.0, FleeThreatReach = 1500.0, FleeBlocked = 1.6, FleeAhead = 1200.0, FleeArrived = 600.0, FleeHealth = 0.5;
    private const double FleeDanger = 6.0, FleeHold = 1.5, FleeStep = 500.0;

    private Position2? _fleeGoal;
    private List<Position2>? _fleePath;
    private double _fleeAt = -100;

    /// <summary>The last flee's refuge, while it holds (for the escape dashes and Flash); null: the usual goal.</summary>
    private Position2? _fleeRefuge;

    /// <summary>The refuge a flee chose at its last reckoning (fountain, turret, point, allies), also noted in the bots report's Steps; empty: none.</summary>
    public string FleeWhy { get; private set; } = "";

    /// <summary>
    /// The point to move to on a retreat whose usual goal is <paramref name="home"/>: <paramref name="home"/> itself when no enemy hero
    /// threatens or its way is clear, else the next waypoint (500 ahead) toward the safest refuge.
    /// </summary>
    private Position2 FleeTo(Observation o, Position2 home)
    {
        var me = o.Self.Unit;
        FleeWhy = "";
        // The Crystal Scar only (owner's case; on Summoner's Rift the bench showed no gain: 25 deaths against 22 in 6 games).
        // Owner, 19 December 2026: "when low" (bench of 19 December 2026: also fleeing at higher health, from a retreat outnumbered, drew more
        // bots into fights on the Crystal Scar).
        if (o.Map != CrystalScar || o.Walkable is null || me.Dead || me.HealthFraction >= FleeHealth || !o.Enemies.Any(e => Threatens(o, e, FleeThreatReach)))
        {
            _fleeRefuge = null;
            _fleeAt = -100;
            return home;
        }
        // Kept for 1.5 s (and recomputed then), so the goal does not flip every decision.
        if (o.Time - _fleeAt >= FleeHold)
        {
            _fleeAt = o.Time;
            (_fleeGoal, _fleePath, var why) = Refuge(o, home);
            _fleeRefuge = _fleeGoal;
            FleeWhy = why;
            if (why.Length > 0) _summonerNotes.Add("flee to: " + why);
        }
        if (_fleeGoal is null || _fleePath is not { Count: > 0 } path) { _fleeRefuge = null; return home; }
        var nearest = 0;
        for (var i = 1; i < path.Count; i++)
            if (Distance(path[i], me.Position) < Distance(path[nearest], me.Position)) nearest = i;
        for (var i = nearest; i < path.Count; i++)
            if (Distance(path[i], me.Position) >= FleeStep) return path[i];
        return path[^1];
    }

    /// <summary>The refuge's direction for an escape cast (a dash, Flash): the flee's refuge while one holds, else its fountain.</summary>
    private Position2 EscapeGoal(Observation o) =>
        _fleeRefuge is Position2 refuge && o.Time - _fleeAt < FleeHold + 0.5 ? refuge : o.OwnFountain;

    private static bool Threatens(Observation o, UnitView e, double within) =>
        !e.Dead && e.Kind == UnitKind.Hero && e.Team != o.Self.Unit.Team && Distance(e.Position, o.Self.Unit.Position) < within;

    /// <summary>
    /// The refuge (null: keep <paramref name="home"/>) and the grid path to it. <paramref name="home"/> is kept unless the first 1200 of the
    /// straight way to it cost 1.6 plain steps a step or more; then the refuge with the cheapest way wins (its fountain by a detour too).
    /// </summary>
    private (Position2? Goal, List<Position2>? Path, string Why) Refuge(Observation o, Position2 home)
    {
        var me = o.Self.Unit;
        var walkable = o.Walkable!;
        var threats = o.Enemies.Where(e => Threatens(o, e, FleeWindow)).ToList();
        var turrets = o.Structures.Where(t => !t.Dead && t.Team != me.Team && t.Kind == UnitKind.Turret &&
            Distance(t.Position, me.Position) < FleeWindow + 1000.0).ToList();
        var speed = Math.Max(me.MoveSpeed, 1.0);

        var n = (int)Math.Ceiling(FleeWindow / FleeCell);
        var w = 2 * n + 1;
        Position2 Center(int c) => new(me.Position.X + (c % w - n) * FleeCell, me.Position.Z + (c / w - n) * FleeCell);
        int CellOf(Position2 p)
        {
            var i = (int)Math.Round((p.X - me.Position.X) / FleeCell) + n;
            var j = (int)Math.Round((p.Z - me.Position.Z) / FleeCell) + n;
            return i < 0 || j < 0 || i >= w || j >= w ? -1 : j * w + i;
        }
        double Weight(Position2 at) => WeightOf(at, threats, turrets);
        double WeightOf(Position2 at, List<UnitView> heroes, List<UnitView> towers)
        {
            var weight = 1.0;
            var mine = Distance(me.Position, at);
            foreach (var e in heroes)
            {
                // Where the enemy gets first, or within its reach of the spot as it arrives, is cut off.
                var reach = Math.Max(350.0, e.AttackRange + e.Radius + me.Radius + 100.0);
                var cut = Distance(e.Position, at) - mine * Math.Max(e.MoveSpeed, 1.0) / speed;
                weight += FleeDanger * Math.Clamp((reach - cut) / reach, 0.0, 1.0);
            }
            foreach (var t in towers)
                if (Distance(t.Position, at) < t.AttackRange + t.Radius + me.Radius + 100.0) { weight += FleeDanger; break; }
            return weight;
        }

        // Its usual way: the first 1200 toward its usual goal, straight. Kept unless a step there costs 1.6 plain steps on average, counting
        // only the enemy heroes and turrets on that side of it (a chaser behind it cuts every way alike; the bench of 19 December 2026 sent bots
        // chased along their lane to a turret ahead of them and held them there).
        var ahead = Toward(me.Position, home, FleeAhead);
        bool Front(UnitView u) => (u.Position.X - me.Position.X) * (ahead.X - me.Position.X) + (u.Position.Z - me.Position.Z) * (ahead.Z - me.Position.Z) > 0.0;
        var front = threats.Where(Front).ToList();
        var frontTurrets = turrets.Where(Front).ToList();
        var sum = 0.0;
        var samples = 0;
        for (var d = FleeCell; d <= FleeAhead; d += FleeCell, samples++) sum += WeightOf(Toward(me.Position, ahead, d), front, frontTurrets);
        if (samples == 0 || sum / samples < FleeBlocked) return (null, null, "");

        // Dijkstra from where it stands, the cost of each step weighted by the danger of the cell it enters.
        var start = n * w + n;
        var cost = new double[w * w];
        var weights = new double[w * w];
        var back = new int[w * w];
        Array.Fill(cost, double.MaxValue);
        Array.Fill(back, -1);
        Array.Fill(weights, -1.0);
        cost[start] = 0.0;
        var open = new PriorityQueue<int, double>();
        open.Enqueue(start, 0.0);
        while (open.TryDequeue(out var c, out var queued))
        {
            if (queued > cost[c]) continue;
            var (ci, cj) = (c % w, c / w);
            for (var dj = -1; dj <= 1; dj++)
                for (var di = -1; di <= 1; di++)
                {
                    if (di == 0 && dj == 0) continue;
                    var (ni, nj) = (ci + di, cj + dj);
                    if (ni < 0 || nj < 0 || ni >= w || nj >= w) continue;
                    var next = nj * w + ni;
                    var at = Center(next);
                    if (Distance(at, me.Position) > FleeWindow || !walkable(at)) continue;
                    var step = FleeCell * (di != 0 && dj != 0 ? 1.4142 : 1.0);
                    if (weights[next] < 0.0) weights[next] = Weight(at);
                    var total = cost[c] + step * weights[next];
                    if (total >= cost[next]) continue;
                    cost[next] = total;
                    back[next] = c;
                    open.Enqueue(next, total);
                }
        }

        // A refuge's cost: its cell's when it lies in the window, else the cheapest reached cell near the window's edge plus the straight
        // distance left (at a plain step's cost).
        (double Cost, int Cell) Reach(Position2 p)
        {
            var cell = CellOf(p);
            if (cell >= 0 && Distance(p, me.Position) <= FleeWindow)
            {
                // The refuge's own cell may be a wall (a turret's footprint): the cheapest reached cell within 300 stands for it.
                var best = (Cost: double.MaxValue, Cell: -1);
                for (var c = 0; c < cost.Length; c++)
                    if (cost[c] < double.MaxValue && Distance(Center(c), p) <= 300.0 && cost[c] < best.Cost) best = (cost[c], c);
                return best;
            }
            var edge = (Cost: double.MaxValue, Cell: -1);
            for (var c = 0; c < cost.Length; c++)
            {
                if (cost[c] == double.MaxValue || Distance(Center(c), me.Position) < FleeWindow - 2.0 * FleeCell) continue;
                var left = Distance(Center(c), p);
                if (cost[c] + left < edge.Cost) edge = (cost[c] + left, c);
            }
            return edge;
        }


        var refuges = new List<(Position2 At, string Why)> { (o.OwnFountain, "fountain") };
        foreach (var t in o.Structures)
            if (!t.Dead && t.Team == me.Team && t.Kind == UnitKind.Turret) refuges.Add((t.Position, "turret"));
        // Not the Crystal Scar's captured points: their guardian (600, weak) stops no dive (bench of 19 December 2026: 21 of 31 bots under 25%
        // that fled to one died within 8 s). Allies only healthy (50%) and not outnumbered where they stand (within 1000).
        foreach (var a in o.Allies)
            if (!a.Dead && a.Id != me.Id && a.Kind == UnitKind.Hero && a.HealthFraction >= 0.5 && Distance(a.Position, me.Position) < FleeWindow &&
                o.Allies.Count(f => !f.Dead && f.Id != me.Id && f.Kind == UnitKind.Hero && Distance(f.Position, a.Position) < 1000.0) >=
                o.Enemies.Count(e => !e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, a.Position) < 1000.0))
                refuges.Add((a.Position, "allies"));

        var chosen = (At: home, Why: "", Cost: double.MaxValue, Cell: -1);
        foreach (var (at, why) in refuges)
        {
            // One it stands at is reached: from there the usual way goes on (or the next refuge).
            if (Distance(at, me.Position) < FleeArrived) continue;
            var r = Reach(at);
            if (r.Cell < 0) continue;
            // An enemy hero standing at the refuge makes it none.
            if (threats.Any(e => Distance(e.Position, at) < 700.0)) continue;
            if (r.Cost < chosen.Cost) chosen = (at, why, r.Cost, r.Cell);
        }
        if (chosen.Why.Length == 0 || chosen.Cell < 0) return (null, null, "");
        var path = new List<Position2> { Center(chosen.Cell) };
        for (var c = back[chosen.Cell]; c >= 0 && c != start; c = back[c]) path.Add(Center(c));
        path.Reverse();
        // Beyond the window, the rest of the way goes straight on to the refuge.
        if (Distance(chosen.At, me.Position) > FleeWindow) path.Add(chosen.At);
        return (chosen.At, path, chosen.Why);
    }
}

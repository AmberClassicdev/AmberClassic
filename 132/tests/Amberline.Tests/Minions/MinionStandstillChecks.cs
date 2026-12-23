using Amberline.Core;
using Amberline.Simulation.Minions;
using Amberline.Simulation.Movement;

namespace Amberline.Tests;

/// <summary>NOT RETAIL (a defect of this server): two ways a lane minion stood still in its lane with its route in hand (MinionAiSystem).</summary>
public static partial class ChampionLiveRegressionChecks
{
    [Check("minions.an-unreachable-lane-head-is-passed-over")]
    public static void AnUnreachableLaneHeadIsPassedOver()
    {
        const double step = 1.0 / 30.0;
        using var match = new Match("Annie", Team.Order);
        var (runtime, enemy) = (match.Runtime, match.Hero(0));
        runtime.Waves!.AutomaticSpawningEnabled = false;
        match.Hero(1).Position = new Position2(13000, 1000);
        enemy.Position = new Position2(1000, 13000);
        var minion = runtime.Waves.SpawnFixture(Team.Chaos, MinionType.Caster, 0, "C", 0.0, 0.0);
        minion.Health = minion.MaxHealth = 100000.0;
        for (var i = 0; i < 120; i++) runtime.Tick(step);
        var laneEnd = minion.Waypoints[^1];

        // A fight, then the enemy leaves; no path reaches the point the saved lane begins with.
        var at = minion.Position;
        enemy.Position = new Position2(at.X - 250.0, at.Z);
        enemy.Health = enemy.MaxHealth = 1000000.0;
        for (var i = 0; i < 40; i++) runtime.Tick(step);
        TestAssert.True(minion.AttackTarget == enemy.NetId && minion.LaneWaypoints.Count > 2, "the minion fights the champion with its lane saved");
        var lane = minion.LaneWaypoints.ToArray();
        Position2? head = null;
        IReadOnlyList<Position2> Plan(Position2 from, Position2 to)
        {
            // Nothing leads to the first lane point asked for, nor to a place beside the lane; the points after it can be reached.
            if (Between(from, minion.Position) > 5.0) return [from, to];
            if (!lane.Any(point => Between(point, to) < 1.0)) return [];
            return Between(to, head ??= to) < 1.0 ? [] : [from, to];
        }
        runtime.Navigation.FindPathOverride = Plan;
        enemy.Position = new Position2(1000, 13000);
        // Off its lane, with a wall between: the straight way back to the lane is closed, only the planner can lead there.
        minion.Position = new Position2(3500, 6200);
        var left = minion.Position;
        for (var i = 0; i < 120; i++) runtime.Tick(step);
        TestAssert.True(minion.MinionState == MinionAiState.March && Between(left, minion.Position) > 600.0,
            FormattableString.Invariant($"the minion is {Between(left, minion.Position):0} units on, 4 s after its target left ({minion.MinionState})"));
        TestAssert.True(minion.Waypoints.Count > 0 && minion.Waypoints[^1] == laneEnd, "the minion keeps the rest of its lane");
    }

    /// <summary>
    /// The solver asks for a new path (RepathAttempts) for a march of several points that a standing body holds. With the client's movement code
    /// (exehost) the wait is the real one: an allied champion stands on the lane, and the client alone needs 0.57 s and four attempts to get past.
    /// The helper writes RepathAttempts back at each step, so the attempts are set by hand only without it: that part reads the answer alone.
    /// </summary>
    [Check("minions.a-held-march-is-planned-round-the-body")]
    public static void AHeldMarchIsPlannedAgain()
    {
        const double step = 1.0 / 30.0;
        using var match = new Match("Annie", Team.Order);
        var runtime = match.Runtime;
        runtime.Waves!.AutomaticSpawningEnabled = false;
        var ally = match.Hero(0);
        ally.Position = new Position2(1000, 13000);
        match.Hero(1).Position = new Position2(13000, 1000);
        var minion = runtime.Waves.SpawnFixture(Team.Order, MinionType.Melee, 0, "C", 0.0, 0.0);
        for (var i = 0; i < 240; i++) runtime.Tick(step);
        TestAssert.True(minion.MinionState == MinionAiState.March && minion.Waypoints.Count > 2, "the minion marches with several points ahead");
        var laneEnd = minion.Waypoints[^1];

        if (runtime.Movement.Engine == MovementEngine.Helper)
        {
            var planned = minion.Waypoints.ToArray();
            var next = planned.First(point => Between(minion.Position, point) > 150.0);
            var away = Between(minion.Position, next);
            ally.Position = new Position2(minion.Position.X + (next.X - minion.Position.X) * 150.0 / away,
                minion.Position.Z + (next.Z - minion.Position.Z) * 150.0 / away);
            ally.Waypoints.Clear();
            double wait = 0.0, longest = 0.0;
            var attempts = 0;
            var newPoint = false;
            for (var i = 0; i < 90; i++)
            {
                var before = minion.Position;
                runtime.Tick(step);
                wait = Between(before, minion.Position) < 0.5 ? wait + step : 0.0;
                longest = Math.Max(longest, wait);
                attempts = Math.Max(attempts, minion.RepathAttempts);
                newPoint |= minion.Waypoints.Any(point => planned.All(old => Between(old, point) > 5.0));
            }
            TestAssert.True(attempts >= 2, $"the ally's body holds the minion ({attempts} attempts)");
            TestAssert.True(newPoint, "the second attempt is answered by a way round");
            TestAssert.True(longest < 0.4, FormattableString.Invariant($"the minion stood {longest:0.00} s before the ally"));
            TestAssert.Equal(laneEnd, minion.Waypoints[^1], "the rest of the lane is kept");
            return;
        }

        Position2? aside = null;
        runtime.Navigation.FindPathOverride = (from, to) => [from, aside ??= new Position2(from.X + 60.0, from.Z - 60.0), to];
        minion.RepathAttempts = 1;
        runtime.Tick(step);
        TestAssert.True(aside is null, "the first attempt is left to the client's bend");
        minion.RepathAttempts = 2;
        runtime.Tick(step);
        runtime.Tick(step);
        TestAssert.True(aside is { } way && minion.Waypoints.Any(point => Between(point, way) < 5.0), "the second is answered by the way round");
        TestAssert.Equal(laneEnd, minion.Waypoints[^1], "the rest of the lane is kept");
    }

    private static double Between(Position2 a, Position2 b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Z - b.Z, 2));
}

using Amberline.Core;
using Amberline.Simulation.Minions;

namespace Amberline.Tests;

/// <summary>A lane minion that begins a swing with a route left is stopped at once (MinionAiSystem.StopWalkAtSwing).</summary>
public static partial class ChampionLiveRegressionChecks
{
    [Check("minions.a-swing-begun-on-the-walk-stops-the-minion")]
    public static void ASwingBegunOnTheWalkStopsTheMinion()
    {
        const double step = 1.0 / 30.0;
        using var match = new Match("Annie", Team.Order);
        var (runtime, enemy) = (match.Runtime, match.Hero(0));
        runtime.Waves!.AutomaticSpawningEnabled = false;
        match.Hero(1).Position = new Position2(13000, 1000);
        enemy.Position = new Position2(1000, 13000);
        var minion = runtime.Waves.SpawnFixture(Team.Chaos, MinionType.Melee, 0, "C", 0.0, 0.0);
        minion.Health = minion.MaxHealth = 100000.0;
        enemy.Health = enemy.MaxHealth = 1000000.0;
        for (var i = 0; i < 120; i++) runtime.Tick(step);
        enemy.Position = new Position2(minion.Position.X - 700.0, minion.Position.Z - 700.0);
        var (walking, start) = (0, (Position2?)null);
        var farthest = 0.0;
        var sinceStart = 0.0;
        for (var i = 0; i < 900 && walking < 4; i++)
        {
            // The target walks off as soon as the minion has swung, so the minion has to walk again before its next swing.
            var had = minion.Waypoints.Count > 0;
            var winding = runtime.Combat.IsWindingUpOn(minion, enemy);
            runtime.Tick(step);
            if (!winding && runtime.Combat.IsWindingUpOn(minion, enemy))
            {
                if (had) { walking++; start = minion.Position; sinceStart = 0.0; }
                else start = null;
            }
            else if (start is { } from && (sinceStart += step) < 0.3)
            {
                farthest = Math.Max(farthest, Math.Sqrt(Math.Pow(minion.Position.X - from.X, 2) + Math.Pow(minion.Position.Z - from.Z, 2)));
                TestAssert.True(sinceStart < 0.1 || minion.Waypoints.Count == 0, "no route is left on the swing");
            }
            if (winding && !runtime.Combat.IsWindingUpOn(minion, enemy))
                enemy.Position = new Position2(enemy.Position.X - 300.0, enemy.Position.Z - 300.0);
        }
        Console.WriteLine($"{walking} swings begun on the walk, at most {farthest:0.0} units on");
        TestAssert.True(walking > 0, "the scenario has a swing begun on the walk");
        TestAssert.True(farthest <= 35.0, $"walked {farthest:0.0} units on after its swing began");
    }
}

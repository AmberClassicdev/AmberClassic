using Amberline.Core;
using Amberline.Simulation.Minions;

namespace Amberline.Tests;

/// <summary>A marching lane minion walks the order its client was sent (MinionAiSystem.WalkMarchOrder).</summary>
public static partial class ChampionLiveRegressionChecks
{
    [Check("minions.a-march-walks-the-order-it-was-sent")]
    public static void AMarchWalksTheOrderItWasSent()
    {
        const double step = 1.0 / 30.0;
        using var match = new Match("Annie", Team.Order);
        var runtime = match.Runtime;
        runtime.Waves!.AutomaticSpawningEnabled = false;
        match.Hero(0).Position = new Position2(-200, 200);
        match.Hero(1).Position = new Position2(14000, 14200);
        var minions = new List<Entity>();
        var (farthest, orders) = (0.0, 0);
        var last = new Dictionary<uint, List<Position2>>();
        for (var i = 0; i < 780; i++)
        {
            // 26 s: none is at an enemy tower yet. A wave as the script spawns it: one minion per lane every 0.8 s, so each has the one before it standing in its way.
            if (i % 24 == 0 && i < 24 * 6)
                foreach (var lane in new[] { "L", "C", "R" })
                    minions.Add(runtime.Waves.SpawnFixture(Team.Order, MinionType.Melee, i / 24, lane, i * step, 0.0));
            runtime.Tick(step);
            foreach (var minion in minions)
            {
                TestAssert.True(minion.MinionState == MinionAiState.March || minion.MinionState == MinionAiState.Idle, $"nothing to fight on the way ({minion.MinionLane} {minion.MinionState} at {minion.Position}, tick {i})");
                // The first path is the whole lane; the short orders follow it.
                if (!last.TryGetValue(minion.NetId, out var path) || !ReferenceEquals(path, minion.AnchorPath))
                {
                    if (path is not null)
                    {
                        orders++;
                        TestAssert.True(minion.AnchorPath.Count <= 3, $"lane {minion.MinionLane}: an order goes round no minion ({minion.AnchorPath.Count} points)");
                    }
                    last[minion.NetId] = minion.AnchorPath;
                }
                farthest = Math.Max(farthest, OffPath(minion.AnchorPath, minion.Position));
            }
        }
        Console.WriteLine($"{orders} orders, at most {farthest:0.0} units off the order");
        TestAssert.True(orders > 18 * 5, $"the minions got their orders ({orders})");
        TestAssert.True(farthest <= 20.0, $"walked {farthest:0.0} units beside its order");
    }

    private static double OffPath(IReadOnlyList<Position2> path, Position2 at)
    {
        var best = double.PositiveInfinity;
        for (var i = 1; i < path.Count; i++)
        {
            var (a, leg) = (path[i - 1], path[i] - path[i - 1]);
            var length = leg.X * leg.X + leg.Z * leg.Z;
            var along = length <= 0.0 ? 0.0 : Math.Clamp(((at.X - a.X) * leg.X + (at.Z - a.Z) * leg.Z) / length, 0.0, 1.0);
            best = Math.Min(best, Between(at, new Position2(a.X + leg.X * along, a.Z + leg.Z * along)));
        }
        return best;
    }
}

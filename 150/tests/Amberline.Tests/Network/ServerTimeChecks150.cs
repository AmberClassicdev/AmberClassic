using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Replication;
using Amberline.Simulation.Bots.Brains;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Tests.Network;

/// <summary>1.0.0.150 (22 December 2026): the shortcuts taken for the server's time answer what the plain work answers.</summary>
public static class ServerTimeChecks150
{
    private const double Around = 15000.0;

    [Check("server-time.match-sight-answers-as-the-grid")]
    public static void MatchSightAnswersAsTheGrid()
    {
        var plain = new NavigationGridVisionEnvironment(NavigationGrid.Load(GameData.Default.Paths));
        var match = new MatchVisionEnvironment(plain);
        var random = new Random(150);
        Position2 Point(Position2 near, double spread) =>
            new(near.X + (random.NextDouble() - 0.5) * spread, near.Z + (random.NextDouble() - 0.5) * spread);
        var middle = new Position2(Around / 2.0, Around / 2.0);
        var (seen, brush) = (0, 0);
        for (var round = 0; round < 20000; round++)
        {
            var turret = Point(middle, Around);
            var viewer = Point(turret, 7000.0);
            // Some viewers stand at the very edge of their sight.
            var radius = random.Next(4) switch { 0 => MinimalBrain.Distance(viewer, turret), 1 => 1350.0, 2 => 3500.0, _ => 1100.0 };
            var expected = plain.TurretLineOfSightTest(viewer, 65.0, radius, turret, 130.0, 88.4);
            TestAssert.Equal(expected, match.TurretLineOfSightTest(viewer, 65.0, radius, turret, 130.0, 88.4), $"turret {turret} from {viewer} at {radius}");
            if (expected) seen++;
            foreach (var selection in new[] { -1.0, 65.0, 130.0 })
            {
                var id = plain.BrushIdAt(viewer, selection);
                TestAssert.Equal(id, match.BrushIdAt(viewer, selection), $"brush at {viewer}");
                TestAssert.Equal(id, match.BrushIdAt(viewer, selection), $"brush at {viewer}, kept");
                if (id is not null) brush++;
            }
        }
        TestAssert.True(seen > 100 && brush > 100, $"the points cover both answers: {seen} turrets seen, {brush} in brush");
    }

    [Check("server-time.walks-do-not-depend-on-what-was-asked-before")]
    public static void WalksDoNotDependOnWhatWasAskedBefore()
    {
        var navigation = NavigationGrid.Load(GameData.Default.Paths);
        var asked = new WalkGrid(point => navigation.IsPathingWalkable(point));
        var random = new Random(150);
        Position2 Point() => new(random.NextDouble() * Around, random.NextDouble() * Around);
        var goal = Point();
        for (var round = 0; round < 200; round++)
        {
            // The far corners first or last: a kept field is carried on from where the question before left it.
            if (round % 20 == 0) goal = Point();
            var from = Point();
            var fresh = new WalkGrid(point => navigation.IsPathingWalkable(point));
            if (round % 2 == 0) fresh.Walk(new Position2(0.0, 0.0), goal);
            var walk = asked.Walk(from, goal);
            TestAssert.Equal(fresh.Walk(from, goal), walk, $"{from} to {goal}");
            TestAssert.True(walk >= MinimalBrain.Distance(from, goal), "never under the straight line");
        }
    }

    [Check("server-time.a-cast-spells-script-is-read-once-for-every-champion")]
    public static void ACastSpellsScriptIsReadOnceForEveryChampion()
    {
        BbScriptSet Set(string champion) => new(new Amberline.Scripting.BuildingBlocks.BbClosure(champion, [], [], [], []), GameData.Default.Paths);
        var first = Set("Annie").FindOrShipped("Disintegrate");
        TestAssert.True(first is not null, "the shipped script is found");
        TestAssert.True(ReferenceEquals(first, Set("Brand").FindOrShipped("Disintegrate")), "and shared");
        TestAssert.True(Set("Annie").FindOrShipped("NoSuchSpell150") is null, "a name with no file stays null");
    }
}

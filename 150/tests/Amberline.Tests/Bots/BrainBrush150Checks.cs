using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>NOT RETAIL (owner, 22 December 2026): what a bot does about a hero that steps into a brush (UtilityBrain.Brush.cs).</summary>
public static partial class BrainChecks
{
    private const int EnemiesAffected = 0x400;

    /// <summary>Alone on a hero on the edge of a long brush, walking into it: one decision with it in sight, the next without.</summary>
    private static (UtilityBrain Brain, Func<double, Observation> Gone) IntoTheBrush(double hp, double health, Action<Observation>? also = null, double at = 3500, int map = 1)
    {
        Observation At(double time)
        {
            var o = map == 1 ? Rift(hp, at) : Lane(hp, at);
            o.Map = map;
            o.Time = time;
            o.Self.Unit.Level = 8;
            o.Self.Unit.MoveSpeed = 330;
            o.Self.Unit.AttackPeriod = 1.4;
            o.Brush = [Enumerable.Range(0, 13).Select(i => new Position2(4000 + 50 * i, 600)).ToList()];
            also?.Invoke(o);
            return o;
        }
        var brain = new UtilityBrain(0, NoHand with { FightRead = 0.0 });
        var seen = At(300.0);
        var foe = Hero(77, 3950, health);
        foe.Level = 8;
        foe.Position = new Position2(3950, 600);
        foe.Path.Add(new Position2(4500, 600));
        seen.Enemies.Add(foe);
        seen.Self.Unit.AttackTarget = 77;
        Run(brain, seen);
        return (brain, At);
    }

    [Check("brain.brush150-goes-in-alone-when-it-wins")]
    public static void FollowsAHeroIntoTheBrush()
    {
        var (brain, gone) = IntoTheBrush(hp: 0.9, health: 200);
        for (var time = 300.1; time < 301.0; time += 0.1)
        {
            var acts = Run(brain, gone(time));
            TestAssert.Equal("brush", brain.Task, $"goes after it alone ({time:0.0})");
            TestAssert.True(acts.All(a => a.Kind != BrainActionKind.Stop), "never stops in front of the brush");
            if (time < 300.15) TestAssert.True(acts.Any(a => a.Kind == BrainActionKind.Move && Math.Abs(a.Point.X - 4000) < 120 && Math.Abs(a.Point.Z - 600) < 120), "walks to where it went in");
        }
        // Found nobody in it: over, and not begun again.
        var there = gone(301.0);
        there.Self.Unit.Position = new Position2(3990, 600);
        Run(brain, there);
        for (var time = 301.1; time < 304.0; time += 0.1) Run(brain, gone(time));
        TestAssert.True(brain.Task != "brush", $"goes on with the game after a look ({brain.Task})");
    }

    [Check("brain.brush150-stays-out-when-it-loses")]
    public static void DoesNotFollowIntoALostFight()
    {
        var (brain, gone) = IntoTheBrush(hp: 0.4, health: 600);
        for (var time = 300.1; time < 306.0; time += 0.1)
        {
            var acts = Run(brain, gone(time));
            TestAssert.False(acts.Any(a => a.Kind == BrainActionKind.Move && Math.Abs(a.Point.X - 4000) < 120 && Math.Abs(a.Point.Z - 600) < 120), $"does not walk in ({time:0.0})");
            if (time > 301.7) TestAssert.True(brain.Task != "brush", "does not wait there either");
        }
    }

    [Check("brain.brush150-shoots-its-guess")]
    public static void ShootsWhereTheHeroShouldBe()
    {
        void Bolt(Observation o)
        {
            o.Self.Unit.Mana = o.Self.Unit.MaxMana = 500;
            for (var slot = 0; slot < 2; slot++)
                o.Self.Spells[slot] = new SpellView { Slot = slot, Name = slot == 0 ? "DarkBindingMissile" : "Bolt", Rank = 1, Ready = o.Time > 300.05 && (slot == 1 || o.Time < 300.15), ManaCost = 60, Targeting = 7,
                    Flags = EnemiesAffected, Range = 1200, LineWidth = 80, MissileSpeed = 1200, CastTime = 0.25 };
        }
        var (brain, gone) = IntoTheBrush(hp: 0.9, health: 200, Bolt);
        var first = Run(brain, gone(300.1)).Single(a => a.Kind == BrainActionKind.Cast);
        TestAssert.True(first.Point.X is > 4100 and < 4400 && Math.Abs(first.Point.Z - 600) < 1, $"ahead of where it was seen, inside the brush ({first.Point.X:0}, {first.Point.Z:0})");
        TestAssert.Equal(0u, first.Target, "at a place, never at the hero");
        var second = Run(brain, gone(300.5)).Single(a => a.Kind == BrainActionKind.Cast);
        TestAssert.True(second.Slot != first.Slot && Math.Abs(second.Point.X - 4000) < 1, $"the second where it went in ({second.Point.X:0})");
        TestAssert.True(Run(brain, gone(302.0)).All(a => a.Kind != BrainActionKind.Cast), "two at most");
        TestAssert.Equal("brush", brain.Task, "and still goes in");

        // A wave between them stops a missile that does not pass through.
        (brain, gone) = IntoTheBrush(hp: 0.9, health: 200, o => { Bolt(o); var m = Minion(10, Team.Chaos, 3750); m.Position = new Position2(3750, 300); o.Minions.Add(m); });
        TestAssert.True(Run(brain, gone(300.1)).All(a => a.Kind != BrainActionKind.Cast), "not into a minion");
    }

    [Check("brain.brush150-same-brush-twice")]
    public static void IsNotKeptAtTheSameBrush()
    {
        // In sight for a moment, gone again: followed each time as long as it is found, twice when the brush is found empty.
        int Follows(bool found)
        {
            var (brain, gone) = IntoTheBrush(hp: 0.9, health: 300);
            var went = 0;
            for (var i = 0; i < 4; i++)
            {
                Run(brain, gone(300.1 + 2 * i));
                if (brain.Task == "brush") went++;
                if (!found)
                {
                    var inside = gone(300.9 + 2 * i);
                    inside.Self.Unit.Position = new Position2(3990, 600);
                    Run(brain, inside);
                }
                var again = gone(301.3 + 2 * i);
                var foe = Hero(77, 3950, 300);
                foe.Level = 8;
                foe.Position = new Position2(3950, 600);
                again.Enemies.Add(foe);
                again.Self.Unit.AttackTarget = 77;
                Run(brain, again);
                again.Time += 0.7;
                Run(brain, again);
            }
            return went;
        }
        TestAssert.Equal(4, Follows(found: true), "a hero found each time is still chased");
        TestAssert.Equal(2, Follows(found: false), "a brush found empty twice is left alone");
    }

    [Check("brain.brush150-every-map")]
    public static void KnowsTheBrushOfEveryMap()
    {
        foreach (var map in new[] { GameMaps.CrystalScar, GameMaps.TwistedTreeline, GameMaps.TwistedTreeline2012 })
        {
            var (brain, gone) = IntoTheBrush(hp: 0.9, health: 200, map: map);
            Run(brain, gone(300.1));
            TestAssert.Equal("brush", brain.Task, $"map {map}");
        }
        foreach (var name in new[] { "Map1", "Map2", "Map3", "Map4", "Map6", "Map8", "Map10" })
        {
            var file = GameDataPaths.Default.Under("LEVELS", name, "AIPath.aimesh_ngrid");
            if (!File.Exists(file)) continue;
            var patches = BrainSeats.BrushPatches(NavigationGrid.LoadFile(file));
            TestAssert.True(patches.Count > 0, $"{name} has brushes");
        }
    }
}

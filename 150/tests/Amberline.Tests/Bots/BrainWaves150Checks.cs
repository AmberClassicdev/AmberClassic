using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>1.0.0.150 (owner, 22 December 2026: "better wave management"): who takes which wave, how far along its lane, and a freeze.</summary>
public static partial class BrainChecks
{
    /// <summary>One lane turret of its own at 2500 on each lane, and an enemy wave of four at each lane's middle.</summary>
    private static Observation ThreeWaves()
    {
        var o = AfterLanes();
        for (var lane = 0; lane < 3; lane++)
        {
            var z = 20000.0 * (1 - lane) / 10.0;
            var own = Turret((uint)(910 + lane), Team.Order, 2500);
            own.Position = new Position2(2500, z);
            own.RoleLane = lane;
            o.Structures.Add(own);
            for (var i = 0; i < 4; i++)
            {
                var m = Minion((uint)(200 + 10 * lane + i), Team.Chaos, 5000 + 30 * i);
                m.Lane = lane;
                m.Position = new Position2(m.Position.X, z);
                o.Minions.Add(m);
            }
        }
        return o;
    }

    [Check("brain.team-mind-every-wave-has-a-taker")]
    public static void EveryWaveHasATaker()
    {
        var o = ThreeWaves();
        // The enemy is alive, seen a moment ago far away in its base: nothing to press or to hold.
        for (var i = 0; i < 5; i++) o.Enemies.Add(Hero((uint)(70 + i), 14000 + 50 * i, 600));
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        var lanes = new uint[] { Me, 60, 61, 62 }.Select(id => mind.OrdersOf(id)).ToList();
        TestAssert.True(lanes.All(l => l.Kind == TeamMind.Errand.Lane), "nothing to take or hold: waves " + string.Join(", ", lanes));
        TestAssert.Equal(3, lanes.Select(l => l.Lane).Distinct().Count(), "each of the three waves has a bot");
    }

    [Check("brain.team-mind-alone-only-as-deep-as-safe")]
    public static void AloneOnlyAsDeepAsSafe()
    {
        double Depth(params double[] enemies)
        {
            var o = ThreeWaves();
            o.Allies.Clear();
            // The side lanes too far for the answer to be another lane.
            foreach (var lane in new[] { 0, 2 })
            {
                var far = o.Lanes[lane].Select(p => new Position2(p.X, p.Z * 10)).ToList();
                o.Lanes[lane].Clear();
                o.Lanes[lane].AddRange(far);
            }
            for (var i = 0; i < enemies.Length; i++) o.Enemies.Add(Hero((uint)(70 + i), enemies[i], 600));
            for (var i = enemies.Length; i < 5; i++) o.DeadEnemies.Add((uint)(70 + i));
            o.EnemiesDead = 5 - enemies.Length;
            var mind = new TeamMind(Team.Order, null);
            mind.See(o);
            return mind.OrdersOf(Me) is { Kind: TeamMind.Errand.Lane } order ? order.Depth : -1.0;
        }
        var clear = Depth(14000, 14050, 14100);
        var three = Depth(7000, 7100, 7200);
        TestAssert.True(clear >= 0.6, $"three enemies far away: it may go past the middle ({clear:0.00})");
        TestAssert.True(three is > 0.0 and < 0.5, $"three close by: it stays on its half ({three:0.00})");
    }

    [Check("brain.utility-150-freeze-is-last-hits-only")]
    public static void FreezeIsLastHitsOnly()
    {
        // A level up on an opponent who keeps his distance, the wave on its own half: striking a full minion would push the wave off.
        Observation Wave(int level, int minions)
        {
            var o = Rift(hp: 1.0, at: 3300);
            o.Time = 400.0;
            o.Self.Unit.Level = level;
            o.Self.Unit.AttackDamage = 50;
            for (var i = 0; i < minions; i++) o.Minions.Add(Minion((uint)(20 + i), Team.Chaos, 3500 + 20 * i, 400));
            for (var i = 0; i < 2; i++) o.Minions.Add(Minion((uint)(10 + i), Team.Order, 3450));
            var foe = Hero(77, 4750, 600);
            foe.Level = 6;
            o.Enemies.Add(foe);
            return o;
        }
        // Its farming alone: whether it trades with him instead is another question.
        bool Swings(Observation o)
        {
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var brain = new UtilityBrain(0, NoHand);
            var acts = new List<BrainAction>();
            typeof(UtilityBrain).GetField("_opponent", hidden)!.SetValue(brain, 77u);
            typeof(UtilityBrain).GetMethod("Farm", hidden)!.Invoke(brain, [o, o.Self.Unit.Position, acts]);
            return acts.Any(a => a is { Kind: BrainActionKind.Attack, Target: >= 20 and < 40 });
        }
        TestAssert.True(Swings(Wave(6, 3)), "level with him: it strikes the wave");
        TestAssert.False(Swings(Wave(8, 3)), "ahead of him: the wave is held, last hits only");
        TestAssert.True(Swings(Wave(8, 9)), "nine against two would reach its turret: it thins them");
    }
}

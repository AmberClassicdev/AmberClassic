using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>1.0.0.150 (owner, 22 December 2026: "three bots at the door of our base, and they still will not go for the nexus turrets").</summary>
public static partial class BrainChecks
{
    /// <summary>
    /// Four healthy bots at the door, the end of their lane, the middle inhibitor down and a wave of theirs inside, 2800 short of the next
    /// structure of the open base; <paramref name="defenders"/> hurt enemies by it.
    /// </summary>
    private static Observation AtTheDoor(UnitKind kind, int defenders)
    {
        var o = AfterLanes();
        foreach (var s in o.Structures) s.Dead = s.RoleLane == 1;
        o.Self.Unit.Position = new Position2(9950, 0);
        for (var i = 0; i < o.Allies.Count; i++) o.Allies[i].Position = new Position2(9900 - 60 * i, 0);
        o.EnemyFountain = new Position2(15500, 0);
        var target = Turret(950, Team.Chaos, 12800);
        (target.RoleLane, target.Targetable, target.Visible) = (-1, true, true);
        if (kind != UnitKind.Turret) (target.Kind, target.AttackDamage, target.AttackRange, target.Health, target.MaxHealth) = (kind, 0, 0, 5500, 5500);
        o.Structures.Add(target);
        for (var i = 0; i < defenders; i++) o.Enemies.Add(Hero((uint)(77 + i), 13300 + 60 * i, health: 200));
        for (var i = defenders; i < 5; i++) o.DeadEnemies.Add((uint)(77 + i));
        o.EnemiesDead = 5 - defenders;
        for (var i = 0; i < 6; i++) o.Minions.Add(Minion((uint)(20 + i), Team.Order, 12250 + 20 * i));
        return o;
    }

    private static (UtilityBrain Brain, List<BrainAction> Acts) GoesIn(Observation o, BotTuning tuning)
    {
        o.Mind = new TeamMind(Team.Order, null);
        o.Mind.See(o);
        TestAssert.Equal((TeamMind.Errand.Press, 950u), (o.Mind.OrdersOf(Me).Kind, o.Mind.OrdersOf(Me).Target), "the team goes for the open base");
        var brain = new UtilityBrain(0, tuning);
        return (brain, Run(brain, o));
    }

    [Check("brain.150-goes-into-the-open-base")]
    public static void BotsGoIntoTheOpenBase()
    {
        foreach (var kind in new[] { UnitKind.Nexus, UnitKind.Turret })
        {
            var (brain, acts) = GoesIn(AtTheDoor(kind, defenders: 2), NoHand);
            TestAssert.Equal("push", brain.Task, $"{kind}: four with their wave against two hurt ones go in from the door");
            TestAssert.True(acts.Any(a => a.Kind == BrainActionKind.Attack && a.Target == 950u), $"{kind}: it is ordered to strike it");
        }
        var (waits, _) = GoesIn(AtTheDoor(UnitKind.Nexus, defenders: 2), NoHand with { Breaches = false });
        TestAssert.True(waits.Task != "push", "without the rule it stands at the door: each counts itself alone there");
    }

    [Check("brain.150-the-last-of-a-siege-catch-up")]
    public static void TheLastOfASiegeCatchUp()
    {
        // Three at the door, two 2300 behind them, two defenders out of sight for a while.
        static TeamMind.Orders Behind(BotTuning tuning)
        {
            var o = AtTheDoor(UnitKind.Turret, defenders: 2);
            foreach (var e in o.Enemies) e.Health = 600;
            o.Allies.Add(Ally(63, 7600, 0));
            o.Allies[2].Position = new Position2(7650, 0);
            var mind = new TeamMind(Team.Order, null, tuning);
            mind.See(o);
            TestAssert.Equal(TeamMind.Errand.Press, mind.OrdersOf(63).Kind, "all five go for it");
            TestAssert.Equal(1.0, mind.OrdersOf(Me).Depth, "the three at the door are not held back");
            return mind.OrdersOf(63);
        }
        TestAssert.Equal(1.0, Behind(BotTuning.Normal).Depth, "nor are the two who come up behind them");
        TestAssert.True(Behind(BotTuning.Normal with { Breaches = false }).Depth < 1.0, "without the rule they stop short, and the three wait for them");
    }

    [Check("brain.150-a-wave-at-the-door-is-not-at-the-nexus")]
    public static void AWaveAtTheDoorIsNotAtTheNexus()
    {
        // The same team against three defenders: with its wave under the turret it goes in, with the wave still at the door it knows it has to come.
        static double Reach(double wave, BotTuning tuning)
        {
            var o = AtTheDoor(UnitKind.Turret, defenders: 0);
            for (var i = 0; i < 6; i++) o.Minions[i].Position = new Position2(wave + 20 * i, 0);
            return new TeamMind(Team.Order, null, tuning).WaveArrives(o, o.Structures[^1]);
        }
        TestAssert.Equal(0.0, Reach(12250, BotTuning.Normal), "under the turret");
        TestAssert.True(Reach(9900, BotTuning.Normal) > 5.0, "at the door: some seconds away");
        TestAssert.Equal(0.0, Reach(9900, BotTuning.Normal with { Breaches = false }), "the lane's end read as the turret itself");
    }
}

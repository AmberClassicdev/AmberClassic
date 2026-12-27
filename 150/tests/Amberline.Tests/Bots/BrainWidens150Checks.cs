using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>1.0.0.150 (23 December 2026): the other lanes before the heart of the base, with no man up (BotTuning.Widens).</summary>
public static partial class BrainChecks
{
    /// <summary>Four with their wave at the nexus's turret, the side lanes' turrets standing or not; five weak ones, <paramref name="dead"/> of them dead.</summary>
    private static Observation BaseOpen(int dead, bool sides)
    {
        var o = AtTheDoor(UnitKind.Turret, defenders: 0);
        foreach (var s in o.Structures.Where(s => s.RoleLane is 0 or 2)) s.Dead = !sides;
        o.DeadEnemies.Clear();
        for (var i = 0; i < 5; i++)
        {
            if (i < dead) o.DeadEnemies.Add((uint)(77 + i));
            else o.Enemies.Add(Hero((uint)(77 + i), 13300 + 60 * i, health: 200));
        }
        o.EnemiesDead = dead;
        return o;
    }

    [Check("brain.150-the-side-lanes-before-the-nexus")]
    public static void TheSideLanesBeforeTheNexus()
    {
        static uint Goes(Observation o, BotTuning tuning) => Weighed(o, tuning).OrdersOf(Me) is { Kind: TeamMind.Errand.Press } order ? order.Target : 0;
        var without = BotTuning.Normal with { Widens = false };
        TestAssert.Equal(950u, Goes(BaseOpen(0, sides: true), without), "without the rule four go for the nexus's turret against five");
        TestAssert.True(Goes(BaseOpen(0, sides: true), BotTuning.Normal) != 950u, "with it they do not while a side lane's turret stands");
        TestAssert.Equal(950u, Goes(BaseOpen(0, sides: false), BotTuning.Normal), "with the side lanes open they do");
        TestAssert.Equal(950u, Goes(BaseOpen(3, sides: true), BotTuning.Normal), "with two more than theirs they do");
        var baron = BaseOpen(0, sides: true);
        baron.Self.Buffs.Add("ExaltedWithBaronNashor");
        TestAssert.True(Goes(baron, BotTuning.Normal) != 950u, "Baron changes nothing to it: its damage is weighed in the fight");
        TestAssert.Equal(950u, Goes(baron, BotTuning.Normal with { Emboldens = true }), "it did when a team with Baron asked less of a siege");
    }

    [Check("brain.150-the-inhibitor-does-not-wait")]
    public static void TheInhibitorDoesNotWait()
    {
        // The middle's inhibitor stands, its turrets do not; the side lanes' turrets stand.
        var o = BaseOpen(0, sides: true);
        var inhibitor = o.Structures[^1];
        (inhibitor.Kind, inhibitor.RoleLane, inhibitor.AttackDamage, inhibitor.AttackRange) = (UnitKind.Inhibitor, 1, 0, 0);
        var order = Weighed(o, BotTuning.Normal).OrdersOf(Me);
        TestAssert.Equal((TeamMind.Errand.Press, 950u), (order.Kind, order.Target), "the inhibitor is taken when it can be, side lanes or not");
    }

    [Check("brain.150-the-group-walks-the-side-lanes")]
    public static void TheGroupWalksTheSideLanes()
    {
        static int Lane(BotTuning tuning)
        {
            var o = BaseOpen(0, sides: true);
            foreach (var e in o.Enemies) (e.Health, e.MaxHealth) = (4000, 4000);
            return Weighed(o, tuning).OrdersOf(Me).Lane;
        }
        TestAssert.Equal(1, Lane(BotTuning.Normal with { Widens = false }), "without the rule the group stays in the open lane");
        TestAssert.True(Lane(BotTuning.Normal) != 1, "with it the group makes for a lane whose turrets stand");
    }

    /// <summary>BotTuning.SallyLead: a fight won at home sends the whole team out, once it is set.</summary>
    [Check("brain.150-a-won-defence-goes-out")]
    public static void AWonDefenceGoesOut()
    {
        static List<TeamMind.Orders> All(int dead, double sally)
        {
            var o = WithBaronUp(dead, 9000);
            o.Camps.Clear();
            // At home and apart: nothing of theirs is within reach.
            o.Self.Unit.Position = new Position2(500, 0);
            for (var i = 0; i < o.Allies.Count; i++) o.Allies[i].Position = new Position2(1000 + 1000 * i, 0);
            var mind = Weighed(o, BotTuning.Normal with { SallyLead = sally });
            return o.Allies.Append(o.Self.Unit).Select(u => mind.OrdersOf(u.Id)).ToList();
        }
        static bool Out(List<TeamMind.Orders> orders) => orders.All(x => x is { Kind: TeamMind.Errand.Lane, Why: "group", Depth: 1.0 }) && orders.Select(x => x.Lane).Distinct().Count() == 1;
        TestAssert.True(!Out(All(2, 7.0)), "by default they wait for one another on their own side");
        TestAssert.True(Out(All(2, 2.0)), "two more than theirs, asked for two: all go out along one lane");
        TestAssert.True(!Out(All(1, 2.0)), "one more than theirs is not enough");
        TestAssert.True(!Out(All(0, 1.0)), "nor is an even team");
    }
}

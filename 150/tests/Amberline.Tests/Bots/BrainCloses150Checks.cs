using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>1.0.0.150 (owner, 22 December 2026: "even 37 minutes is long"): what a team does with a won fight on the Rift (BotTuning.Closes).</summary>
public static partial class BrainChecks
{
    private static readonly BotTuning Lets = BotTuning.Normal with { Closes = false };

    private static TeamMind Weighed(Observation o, BotTuning tuning)
    {
        var mind = new TeamMind(Team.Order, null, tuning);
        mind.See(o);
        return mind;
    }

    /// <summary>Five healthy ones in the middle, <paramref name="dead"/> of theirs dead, Baron up <paramref name="away"/> from them and their turrets far.</summary>
    private static Observation WithBaronUp(int dead, double away)
    {
        var o = AfterLanes();
        o.Time = 1500.0;
        o.Allies.Add(Ally(63, 4720, 0));
        foreach (var u in o.Allies.Append(o.Self.Unit)) (u.AttackDamage, u.MoveSpeed) = (220, 340);
        o.BaronCamp = 12;
        o.Camps.Add(new CampView { Index = 12, Position = new Position2(5000, away), Monsters = [Beast(8000, 100)] });
        for (var i = 0; i < dead; i++) o.DeadEnemies.Add((uint)(77 + i));
        for (var i = 0; i < dead; i++) o.EnemyRespawns[(uint)(77 + i)] = 5.0 + 10.0 * i;
        o.EnemiesDead = dead;
        return o;
    }

    [Check("brain.150-a-won-fight-is-worth-baron")]
    public static void AWonFightIsWorthBaron()
    {
        // Twenty-five seconds away.
        var far = 25.0 * 340.0 + 500.0;
        TestAssert.Equal((TeamMind.Errand.Boss, 12u), (Weighed(WithBaronUp(3, far), BotTuning.Normal).OrdersOf(Me).Kind, Weighed(WithBaronUp(3, far), BotTuning.Normal).OrdersOf(Me).Target),
            "three of theirs dead: the five walk to Baron");
        TestAssert.True(Weighed(WithBaronUp(3, far), Lets).OrdersOf(Me).Kind != TeamMind.Errand.Boss, "without the rule he is too far");
        TestAssert.True(Weighed(WithBaronUp(0, far), BotTuning.Normal).OrdersOf(Me).Kind != TeamMind.Errand.Boss, "with none of theirs dead he is too far still");
    }

    [Check("brain.150-three-finish-the-baron-four-began")]
    public static void ThreeFinishTheBaronFourBegan()
    {
        static TeamMind.Errand Left(BotTuning tuning)
        {
            var o = WithBaronUp(3, 600.0);
            o.Allies.RemoveAt(3);
            var mind = Weighed(o, tuning);
            TestAssert.Equal(TeamMind.Errand.Boss, mind.OrdersOf(Me).Kind, "four go for him");
            // One of them has to go home.
            o.Allies[2].Health = 60;
            o.Time += 1.5;
            mind.See(o);
            return mind.OrdersOf(Me).Kind;
        }
        TestAssert.Equal(TeamMind.Errand.Boss, Left(BotTuning.Normal), "the three others stay on him");
        TestAssert.True(Left(Lets) != TeamMind.Errand.Boss, "without the rule they leave him");
    }

    [Check("brain.150-an-even-siege-of-the-base-has-to-be-won")]
    public static void AnEvenSiegeOfTheBaseHasToBeWon()
    {
        // Four against four stronger ones at the turret of the nexus, with a wave.
        static Observation Even(int dead, double health = 360)
        {
            var o = AtTheDoor(UnitKind.Turret, defenders: 0);
            // The side lanes are open too (BotTuning.Widens).
            foreach (var s in o.Structures.Where(s => s.RoleLane >= 0)) s.Dead = true;
            o.DeadEnemies.Clear();
            for (var i = 0; i < 5; i++)
            {
                if (i < dead) { o.DeadEnemies.Add((uint)(77 + i)); continue; }
                var e = Hero((uint)(77 + i), 13300 + 60 * i, health: health);
                o.Enemies.Add(e);
            }
            o.EnemiesDead = dead;
            return o;
        }
        TestAssert.Equal(TeamMind.Errand.Press, Weighed(Even(0), Lets).OrdersOf(Me).Kind, "without the rule they go in behind their wave and bear the loss");
        TestAssert.True(Weighed(Even(0), BotTuning.Normal).OrdersOf(Me).Kind != TeamMind.Errand.Press, "with it they do not");
        TestAssert.Equal(TeamMind.Errand.Press, Weighed(Even(0, 200), BotTuning.Normal).OrdersOf(Me).Kind, "but for a fight they win they go in still");
        TestAssert.Equal(TeamMind.Errand.Press, Weighed(Even(3), BotTuning.Normal).OrdersOf(Me).Kind, "with three of theirs dead they do");
    }

    [Check("brain.150-nobody-shops-in-a-won-fight")]
    public static void NobodyShopsInAWonFight()
    {
        // Two of theirs left and the first of the dead back in a moment: the window is as good as closed, the fight still won.
        static (bool Rout, string Task) After(BotTuning tuning, int dead)
        {
            var o = WithBaronUp(dead, 14000.0);
            o.Camps.Clear();
            foreach (var s in o.Structures) s.Dead = false;
            o.Shop = new FakeShop { Recommended = [3157, 3135] };
            o.Self.Gold = 5000;
            o.Mind = Weighed(o, tuning);
            var brain = new UtilityBrain(0, NoHand with { Closes = tuning.Closes });
            Run(brain, o);
            return (o.Mind.Rout, brain.Task);
        }
        TestAssert.True(After(BotTuning.Normal, 3).Rout, "five against two");
        TestAssert.False(After(Lets, 3).Rout, "not without the rule");
        TestAssert.False(After(BotTuning.Normal, 1).Rout, "five against four is no rout");
        TestAssert.Equal("recall", After(Lets, 3).Task, "without the rule it goes home to spend its gold");
        TestAssert.True(After(BotTuning.Normal, 3).Task is not ("recall" or "to-recall"), "with it it stays");
    }

    /// <summary>Five healthy ones with no wave at the turret of the nexus, all of theirs dead.</summary>
    private static Observation UnderTheLastTurret()
    {
        var o = AtTheDoor(UnitKind.Turret, defenders: 0);
        o.Minions.Clear();
        o.Allies.Add(Ally(63, 12250, 0));
        for (var i = 0; i < o.Allies.Count; i++) o.Allies[i].Position = new Position2(12240 - 20 * i, 0);
        o.Self.Unit.Position = new Position2(12300, 0);
        foreach (var u in o.Allies.Append(o.Self.Unit)) (u.AttackDamage, u.MoveSpeed, u.Health, u.MaxHealth) = (220, 340, 2000, 2000);
        for (var i = 0; i < 5; i++) o.EnemyRespawns[(uint)(77 + i)] = 25.0 + i;
        return o;
    }

    private static (string Task, List<BrainAction> Acts) Goes(Observation o, BotTuning tuning)
    {
        o.Mind = Weighed(o, tuning);
        TestAssert.Equal((TeamMind.Errand.Press, 950u), (o.Mind.OrdersOf(Me).Kind, o.Mind.OrdersOf(Me).Target), "the team goes for the turret");
        var brain = new UtilityBrain(0, NoHand with { Closes = tuning.Closes });
        var acts = Run(brain, o);
        return (brain.Task, acts);
    }

    [Check("brain.150-the-team-stays-under-the-last-turret")]
    public static void TheTeamStaysUnderTheLastTurret()
    {
        static string Shot(BotTuning tuning, double health)
        {
            var o = UnderTheLastTurret();
            o.Structures[^1].AttackTarget = Me;
            o.Self.Unit.Health = health * 2000.0;
            return Goes(o, tuning).Task;
        }
        TestAssert.Equal("push", Shot(BotTuning.Normal, 0.9), "five on it, nobody there to defend it: its first shot sends no one home");
        TestAssert.True(Shot(BotTuning.Normal, 0.4) != "push", "under half of its health it lets the turret take another");
        TestAssert.True(Shot(Lets, 0.9) != "push", "without the rule it turns back at the first shot");
    }

    [Check("brain.150-waves-are-left-on-the-way-to-a-won-fight")]
    public static void WavesAreLeftOnTheWay()
    {
        static string Way(BotTuning tuning)
        {
            var o = UnderTheLastTurret();
            o.Self.Unit.Position = new Position2(6000, 0);
            for (var i = 0; i < 4; i++) o.Minions.Add(Minion((uint)(40 + i), Team.Chaos, 6400 + 20 * i));
            return Goes(o, tuning).Task;
        }
        TestAssert.Equal("to-siege", Way(BotTuning.Normal), "it walks on past four minions");
        TestAssert.True(Way(Lets) is not "to-siege", "without the rule it stops for them");
    }

    [Check("brain.150-it-walks-to-an-inhibitor-out-of-sight")]
    public static void ItWalksToAnInhibitorOutOfSight()
    {
        static List<BrainAction> Sent(BotTuning tuning)
        {
            var o = UnderTheLastTurret();
            var s = o.Structures[^1];
            (s.Kind, s.AttackDamage, s.AttackRange, s.Visible) = (UnitKind.Inhibitor, 0, 0, false);
            var (task, acts) = Goes(o, tuning);
            TestAssert.Equal("push", task, "it goes for it");
            return acts;
        }
        TestAssert.True(Sent(BotTuning.Normal).All(a => a.Kind != BrainActionKind.Attack), "an attack on what it does not see is no order");
        TestAssert.True(Sent(BotTuning.Normal).Any(a => a.Kind == BrainActionKind.Move && a.Point.X > 12300), "it walks up to it");
        TestAssert.True(Sent(Lets).Any(a => a.Kind == BrainActionKind.Attack), "without the rule it stands there with that order");
    }

    [Check("brain.150-a-siege-is-weighed-against-who-can-come")]
    public static void ASiegeIsWeighedAgainstWhoCanCome()
    {
        // Four with their wave at the middle turret; four of theirs in sight <away> from it.
        static TeamMind.Errand With(BotTuning tuning, double away)
        {
            var o = AfterLanes();
            for (var i = 0; i < 8; i++) o.Minions.Add(Minion((uint)(20 + i), Team.Order, 7000 + 20 * i));
            o.Self.Unit.Position = new Position2(6400, 0);
            for (var i = 0; i < o.Allies.Count; i++) o.Allies[i].Position = new Position2(6380 - 20 * i, 0);
            foreach (var s in o.Structures) (s.Health, s.MaxHealth) = (4000, 4000);
            for (var i = 0; i < 4; i++)
            {
                var e = Hero((uint)(77 + i), 7500 + away + 40 * i, health: 1500);
                (e.MaxHealth, e.AttackDamage) = (1500, 120);
                o.Enemies.Add(e);
            }
            return Weighed(o, tuning).OrdersOf(Me).Kind;
        }
        // At 330 a second they are ten seconds away.
        TestAssert.Equal(TeamMind.Errand.Press, With(BotTuning.Normal, 4000), "they strike the turret until the others come");
        TestAssert.True(With(BotTuning.Normal, 900) != TeamMind.Errand.Press, "against four stronger ones by it they do not");
        TestAssert.True(With(Lets, 4000) != TeamMind.Errand.Press, "without the rule four in sight that far count as there");
    }
}

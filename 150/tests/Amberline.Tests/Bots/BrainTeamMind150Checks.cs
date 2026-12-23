using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>1.0.0.150 (owner, 22 December 2026: the bots' overhaul): the team's mind on hand-built observations.</summary>
public static partial class BrainChecks
{
    private static TeamMind.Fighter Fighting(double health = 1500, double damage = 90, double arrives = 0.0) => new()
    {
        Id = 1, Health = health, Armor = 50, Resist = 40, Physical = damage, BurstPhysical = 300, Weight = 1.0, Worth = 1.0, Arrives = arrives,
    };

    [Check("brain.team-mind-judges-a-fight")]
    public static void TeamMindJudgesAFight()
    {
        static List<TeamMind.Fighter> Side(int count, double health = 1500) => Enumerable.Range(0, count).Select(_ => Fighting(health)).ToList();
        TestAssert.Near(0.0, TeamMind.Judge(Side(3), Side(3)), 0.35, "even sides: nobody's fight");
        TestAssert.True(TeamMind.Judge(Side(3), Side(2)) > 0.6, "three on two is won");
        TestAssert.True(TeamMind.Judge(Side(2), Side(3)) < -0.6, "two on three is lost");
        TestAssert.True(TeamMind.Judge(Side(2), Side(2, 500)) > TeamMind.Judge(Side(2), Side(2)) + 0.5, "hurt enemies are easier");
        var late = Side(2);
        late.Add(Fighting(arrives: 11.0));
        TestAssert.True(TeamMind.Judge(late, Side(3)) < TeamMind.Judge(Side(3), Side(3)) - 0.5, "a teammate who comes too late hardly counts");
        var turret = Side(3);
        turret.Add(new TeamMind.Fighter { Turret = true, Health = 1e9, Physical = 250, Weight = 1.0 });
        TestAssert.True(TeamMind.Judge(Side(3), turret) < TeamMind.Judge(Side(3), Side(3)) - 0.3, "their turret strikes too");
    }

    /// <summary>Four healthy allies in the middle of the Rift after the lane phase, every lane's enemy turret standing.</summary>
    private static Observation AfterLanes()
    {
        var o = Rift(hp: 1.0, at: 5000);
        o.Time = 1000.0;
        o.EnemyChampions.AddRange(["Annie", "Ashe", "Garen", "Jax", "Sona"]);
        for (var i = 0; i < 3; i++) o.Allies.Add(Ally((uint)(60 + i), 4900 - 60 * i, 0));
        for (var lane = 0; lane < 3; lane++)
        {
            var z = 20000.0 * (1 - lane) / 10.0;
            o.Lanes[lane].Clear();
            o.Lanes[lane].AddRange([new Position2(0, z), new Position2(5000, z), new Position2(10000, z)]);
            var turret = Turret((uint)(900 + lane), Team.Chaos, 7500);
            turret.Position = new Position2(7500, z);
            turret.RoleLane = lane;
            o.Structures.Add(turret);
        }
        return o;
    }

    [Check("brain.jungler-leaves-a-camp-for-a-won-gank")]
    public static void JunglerLeavesACampForAWonGank()
    {
        // Its wolves are up: it goes to the lane all the same when its team's mind expects to win there, and stays when it does not.
        static Observation Seen(double prey, double time)
        {
            var o = Rift(hp: 1.0, at: 1000);
            o.Time = time;
            o.Jungler = true;
            o.EnemyChampions.Add("Annie");
            o.Self.Unit.Level = 5;
            o.Self.Unit.MoveSpeed = 340;
            o.Self.Unit.Position = new Position2(3000, -1500);
            o.Camps.Add(new CampView { Index = 2, Position = new Position2(2000, -3000), Own = true });
            o.Enemies.Add(Hero(77, 5000, health: prey));
            o.Allies.Add(Ally(2, 4600, 200));
            o.Mind = new TeamMind(Team.Order, null);
            o.Mind.See(o);
            return o;
        }
        static string Plays(double prey, bool ganks)
        {
            var o = Seen(prey, 400.0);
            var brain = new UtilityBrain(0, BotTuning.Hard with { FullClear = false, Human = false, Ganks = ganks });
            Run(brain, o);
            return brain.Task;
        }
        TestAssert.Equal("gank", Plays(600, ganks: true), "two on one hurt hero");
        TestAssert.Equal("jungle", Plays(600, ganks: false), "without the rule its camps come first");
        TestAssert.Equal("jungle", Plays(9000, ganks: true), "two on one they cannot beat");
        // The laners hear of it as long as it lasts, not only as it starts.
        var told = Seen(600, 400.0);
        var ganker = new UtilityBrain(0, BotTuning.Hard with { FullClear = false, Human = false });
        Run(ganker, told);
        told.Time += 1.0;
        told.Mind!.See(told);
        Run(ganker, told);
        TestAssert.True(ganker.Events.Any(e => e is { Kind: "gank", Enemy: 77 } && e.Until > told.Time), "a second word a second later");
        // Asked for during its first full clear: the same fights.
        string Asked(double prey, int level)
        {
            var o = Seen(prey, 200.0);
            o.Self.Unit.Level = level;
            var brain = new UtilityBrain(0, BotTuning.Hard with { FullClear = true, Human = false });
            brain.RequestGank(1, 2, "mid", o.Time);
            Run(brain, o);
            return string.Join(" | ", brain.Said);
        }
        TestAssert.True(Asked(600, 5).Contains("omw mid"), $"a won fight is worth the rest of the clear ({Asked(600, 5)})");
        TestAssert.True(Asked(9000, 5).Contains("After my full clear"), $"a lost one is not ({Asked(9000, 5)})");
        TestAssert.True(Asked(600, 2).Contains("After my full clear"), $"nor at level two ({Asked(600, 2)})");
    }

    [Check("brain.team-mind-goes-where-its-wave-is")]
    public static void TeamMindGoesWhereItsWaveIs()
    {
        // Eight of its minions at the top turret and nobody to answer: the whole team takes that turret, not the middle it stands in.
        var o = AfterLanes();
        for (var i = 0; i < 8; i++)
        {
            var m = Minion((uint)(20 + i), Team.Order, 7000 + 20 * i);
            m.Lane = 0;
            m.Position = new Position2(m.Position.X, 2000);
            o.Minions.Add(m);
        }
        for (var i = 0; i < 5; i++) o.DeadEnemies.Add((uint)(70 + i));
        o.EnemiesDead = 5;
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        foreach (var id in new uint[] { Me, 60, 61, 62 })
        {
            TestAssert.Equal(TeamMind.Errand.Press, mind.OrdersOf(id).Kind, $"bot {id:X} goes for a structure");
            TestAssert.Equal(900u, mind.OrdersOf(id).Target, $"bot {id:X}: the top turret, where the wave is");
        }
    }

    [Check("brain.team-mind-one-call-for-a-fight")]
    public static void TeamMindMakesOneCallForAFight()
    {
        var o = AfterLanes();
        o.Enemies.Add(Hero(77, 5600, health: 300));
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        foreach (var id in new uint[] { Me, 60, 61, 62 })
        {
            TestAssert.Equal(TeamMind.Stance.Engage, mind.FightOf(id).Stance, $"bot {id:X}: four on a hurt one, all go in");
            TestAssert.Equal(77u, mind.FightOf(id).Focus, "on the same hero");
        }
        var few = AfterLanes();
        few.Allies.Clear();
        few.Self.Unit.Health = 250;
        for (var i = 0; i < 3; i++) few.Enemies.Add(Hero((uint)(77 + i), 5700 + 50 * i, health: 600));
        var other = new TeamMind(Team.Order, null);
        other.See(few);
        TestAssert.Equal(TeamMind.Stance.Leave, other.FightOf(Me).Stance, "one hurt against three leaves");
    }

    [Check("brain.team-mind-spares-a-turret-without-its-wave")]
    public static void TeamMindSparesATurretWithoutItsWave()
    {
        // Five dead and nobody to defend, but none of its minions there either: the turret would shoot the heroes, and stand longer than they do.
        var o = AfterLanes();
        for (var i = 0; i < 5; i++) o.DeadEnemies.Add((uint)(70 + i));
        o.EnemiesDead = 5;
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        foreach (var id in new uint[] { Me, 60, 61, 62 })
            TestAssert.True(mind.OrdersOf(id).Kind != TeamMind.Errand.Press, $"bot {id:X}: a whole turret is not struck bare-handed");
        // The same one nearly down falls before its shots tell.
        var nearly = AfterLanes();
        for (var i = 0; i < 5; i++) nearly.DeadEnemies.Add((uint)(70 + i));
        nearly.EnemiesDead = 5;
        foreach (var s in nearly.Structures) s.Health = 80;
        var other = new TeamMind(Team.Order, null);
        other.See(nearly);
        TestAssert.Equal(TeamMind.Errand.Press, other.OrdersOf(Me).Kind, "a turret nearly down is finished without a wave");
    }

    [Check("brain.team-mind-keeps-a-siege-it-would-not-dive")]
    public static void TeamMindKeepsASiegeItWouldNotDive()
    {
        // Four on four, theirs under their turret, ours out of its reach: not to be dived, nor a reason to go.
        var o = AfterLanes();
        for (var i = 0; i < 4; i++) o.Enemies.Add(Hero((uint)(77 + i), 7300 + 40 * i, health: 600));
        o.Self.Unit.Position = new Position2(6400, 0);
        for (var i = 0; i < 3; i++) o.Allies[i].Position = new Position2(6380 - 40 * i, 0);
        foreach (var u in o.Allies.Append(o.Self.Unit)) (u.Health, u.MaxHealth, u.Level, u.AttackDamage) = (600, 600, 3, 50);
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        var stance = mind.FightOf(Me).Stance;
        TestAssert.True(stance is TeamMind.Stance.Even, $"out of the turret's reach they hold ({stance}, {mind.FightOf(Me).Edge:0.00})");
        // Within its reach they would be shot at on even terms: they leave.
        o.Self.Unit.Position = new Position2(6900, 0);
        foreach (var u in o.Allies) u.Position = new Position2(6880, 0);
        var under = new TeamMind(Team.Order, null);
        under.See(o);
        TestAssert.Equal(TeamMind.Stance.Leave, under.FightOf(Me).Stance, "under it, they do not stay");
        // With seventeen grown minions of theirs around them they are the stronger side.
        for (var i = 0; i < 17; i++)
        {
            var m = Minion((uint)(100 + i), Team.Order, 6900 + 20 * i);
            (m.AttackDamage, m.AttackPeriod) = (60, 1.0);
            o.Minions.Add(m);
        }
        o.Time += 1.0;
        under.See(o);
        o.Time += 1.0;
        under.See(o);
        TestAssert.True(under.FightOf(Me).Stance != TeamMind.Stance.Leave, $"nobody turns back with two waves around ({under.FightOf(Me).Edge:0.00})");
    }

    [Check("brain.team-mind-fears-those-it-does-not-see")]
    public static void TeamMindFearsThoseItDoesNotSee()
    {
        static List<TeamMind.Fighter> Side(int count, double weight = 1.0) => Enumerable.Range(0, count).Select(_ => Fighting() with { Weight = weight }).ToList();
        // Alone where three may come with a chance of a third: a third of a death, not three easy kills.
        TestAssert.Near(TeamMind.Judge(Side(1), Side(3)) / 3.0, TeamMind.Expect(Side(1), [], Side(3, 1.0 / 3.0)), 0.01, "their chance times what they do together");
        TestAssert.True(TeamMind.Expect(Side(1), [], Side(3, 1.0 / 3.0)) < -0.25, "worse than a wave is worth");
        TestAssert.Near(TeamMind.Judge(Side(2), Side(1)), TeamMind.Expect(Side(2), Side(1), []), 0.001, "nobody missing: the fight in sight");
    }

    private static UnitView Grown(UnitView u)
    {
        (u.Health, u.MaxHealth, u.HealthAtAttack, u.Level, u.AttackDamage, u.Armor, u.SpellBlock) = (1500, 1500, 1500, 11, 90, 60, 40);
        return u;
    }

    [Check("brain.team-mind-follows-its-wave-to-a-turret")]
    public static void TeamMindFollowsItsWaveToATurret()
    {
        // Eight of its minions at the middle turret, four of ours by them, and the five enemies last seen ten seconds ago or more, far away.
        var o = AfterLanes();
        for (var i = 0; i < 8; i++) o.Minions.Add(Minion((uint)(20 + i), Team.Order, 7000 + 20 * i));
        for (var i = 0; i < 5; i++) o.Enemies.Add(Grown(Hero((uint)(77 + i), 9800 + 20 * i, health: 600)));
        foreach (var u in o.Allies.Append(o.Self.Unit)) Grown(u);
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        o.Enemies.Clear();
        o.Time += 12.0;
        mind.See(o);
        TestAssert.Equal((TeamMind.Errand.Press, 901u), (mind.OrdersOf(Me).Kind, mind.OrdersOf(Me).Target), "the turret their wave is at, with nobody in sight");
        // The five stand at the turret: four do not go.
        for (var i = 0; i < 5; i++) o.Enemies.Add(Grown(Hero((uint)(77 + i), 7600 + 20 * i, health: 600)));
        o.Time += 20.0;
        var other = new TeamMind(Team.Order, null);
        other.See(o);
        TestAssert.True(other.OrdersOf(Me).Kind != TeamMind.Errand.Press, "not into five who stand there");
    }

    [Check("brain.team-mind-keeps-to-its-plan")]
    public static void TeamMindKeepsToItsPlan()
    {
        var o = AfterLanes();
        for (var i = 0; i < 8; i++) o.Minions.Add(Minion((uint)(20 + i), Team.Order, 7000 + 20 * i));
        for (var i = 0; i < 5; i++) o.Enemies.Add(Grown(Hero((uint)(77 + i), 9800 + 20 * i, health: 600)));
        foreach (var u in o.Allies.Append(o.Self.Unit)) Grown(u);
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        o.Enemies.Clear();
        o.Time += 12.0;
        mind.See(o);
        TestAssert.Equal(901u, mind.OrdersOf(Me).Target, "the middle turret, its wave there");
        // A larger wave comes to the next lane's turret: the one begun is not left for it.
        for (var i = 0; i < 12; i++)
        {
            var other = Minion((uint)(40 + i), Team.Order, 7000 + 20 * i);
            (other.Lane, other.Position) = (0, new Position2(7000 + 20 * i, 2000));
            o.Minions.Add(other);
        }
        for (var second = 0; second < 6; second++)
        {
            o.Time += 1.0;
            mind.See(o);
            TestAssert.Equal(901u, mind.OrdersOf(Me).Target, "still the one begun");
        }
        // Five who win are a reason to leave it at once.
        for (var i = 0; i < 5; i++) o.Enemies.Add(Grown(Hero((uint)(77 + i), 7400 + 20 * i, health: 600)));
        for (var i = 0; i < 2; i++) o.Allies[i].Dead = true;
        o.Time += 1.0;
        mind.See(o);
        TestAssert.True(mind.OrdersOf(Me).Kind != TeamMind.Errand.Press, "not into five, with two of ours down");
    }

    [Check("brain.team-mind-defends-as-one")]
    public static void TeamMindDefendsAsOne()
    {
        // Three of them come down the middle to our turret there; four of ours stand by the next lane.
        var o = AfterLanes();
        var turret = Turret(800, Team.Order, 2500);
        (turret.RoleLane, turret.Targetable) = (1, true);
        o.Structures.Add(turret);
        var four = o.Allies.Append(o.Self.Unit).ToList();
        for (var i = 0; i < 4; i++) (Grown(four[i]).Position, four[i].MoveSpeed) = (new Position2(2400 + 60 * i, 1900), 330);
        for (var i = 0; i < 3; i++) o.Enemies.Add(Grown(Hero((uint)(77 + i), 4700 + 30 * i, health: 600)));
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        var order = mind.OrdersOf(Me);
        TestAssert.Equal((TeamMind.Errand.Defend, 800u, "meet"), (order.Kind, order.Target, order.Why), "called before the turret is struck");
        TestAssert.True(order.At.X < 2000 && Math.Abs(order.At.Z) < 1, $"to a place behind it ({order.At.X:0}, {order.At.Z:0})");
        foreach (var u in four) u.Position = new Position2(1500, 0);
        o.Time += 1.0;
        mind.See(o);
        TestAssert.Equal("defend", mind.OrdersOf(Me).Why, "together there, they go in");
        // Two against five give an outer turret up.
        for (var i = 3; i < 5; i++) o.Enemies.Add(Grown(Hero((uint)(77 + i), 4700 + 30 * i, health: 600)));
        o.Allies[0].Dead = o.Allies[1].Dead = true;
        var few = new TeamMind(Team.Order, null);
        few.See(o);
        TestAssert.True(few.OrdersOf(Me).Kind != TeamMind.Errand.Defend, "nobody dies for an outer turret");
        // Nor one alone against three, whatever the turret does.
        o.Allies[2].Dead = true;
        o.Enemies.RemoveRange(o.Enemies.Count - 2, 2);
        var one = new TeamMind(Team.Order, null);
        one.See(o);
        TestAssert.True(one.OrdersOf(Me).Kind != TeamMind.Errand.Defend, "one does not hold three");
    }

    [Check("brain.team-mind-an-easy-team-answers-together")]
    public static void TeamMindAnEasyTeamAnswersTogether()
    {
        // About two calls in three are taken up by an easy team, by all of it, and the answer holds for a while.
        var mind = new TeamMind(Team.Order, null);
        var yes = 0;
        for (uint target = 1; target <= 1000; target++)
        {
            if (mind.Heeds(target, 0.65, 1000.0)) yes++;
            var first = mind.Heeds(target, 0.65, 1000.0);
            for (var t = 1001.0; t < 1039.0; t++) TestAssert.Equal(first, mind.Heeds(target, 0.65, t), "the same answer for 40 s");
            for (var t = 1040.0; first && t < 1100.0; t++) TestAssert.True(mind.Heeds(target, 0.65, t), "a siege taken up is seen through");
            TestAssert.True(mind.Heeds(target, 1.0, 1000.0), "a hard team always does");
        }
        TestAssert.True(yes is > 580 and < 720, $"{yes} of 1000");
    }

    [Check("brain.team-mind-leaves-a-turret-to-its-wave")]
    public static void TeamMindLeavesATurretToItsWave()
    {
        // Twelve grown minions at a bottom turret with a sliver of health, all of ours far up the top lane: it falls without them.
        var o = AfterLanes();
        for (var i = 0; i < 12; i++)
        {
            var m = Minion((uint)(20 + i), Team.Order, 7000 + 20 * i);
            // On its own lane, 2000 below the middle.
            (m.Lane, m.Position, m.AttackDamage, m.AttackPeriod) = (2, new Position2(m.Position.X, -2000), 60, 1.0);
            o.Minions.Add(m);
        }
        foreach (var s in o.Structures.Where(s => s.RoleLane == 2)) (s.Health, s.MaxHealth) = (300, 2000);
        foreach (var u in o.Allies.Append(o.Self.Unit)) (Grown(u).Position, u.MoveSpeed) = (new Position2(1000, 4000), 330);
        for (var i = 0; i < 5; i++) o.DeadEnemies.Add((uint)(70 + i));
        o.EnemiesDead = 5;
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        mind.See(o);
        TestAssert.True(mind.OrdersOf(Me) is not { Kind: TeamMind.Errand.Press, Target: 902u }, "nobody walks to a turret that falls first");
    }

    [Check("brain.team-mind-comes-home-for-its-base")]
    public static void TeamMindComesHomeForItsBase()
    {
        // Three of them at our middle inhibitor, all four of ours far down the bottom lane with a wave at the turret there: too far to walk, a
        // Recall away.
        var o = AfterLanes();
        for (var i = 0; i < 8; i++)
        {
            var m = Minion((uint)(20 + i), Team.Order, 7000 + 20 * i);
            (m.Lane, m.Position) = (2, new Position2(m.Position.X, 0));
            o.Minions.Add(m);
        }
        var inhibitor = Turret(810, Team.Order, 1200);
        (inhibitor.Kind, inhibitor.RoleLane, inhibitor.Targetable, inhibitor.AttackDamage) = (UnitKind.Inhibitor, 1, true, 0);
        (inhibitor.Health, inhibitor.MaxHealth) = (4000, 4000);
        o.Structures.Add(inhibitor);
        var four = o.Allies.Append(o.Self.Unit).ToList();
        for (var i = 0; i < 4; i++) (Grown(four[i]).Position, four[i].MoveSpeed) = (new Position2(9500 + 30 * i, 0), 330);
        for (var i = 0; i < 3; i++) o.Enemies.Add(Grown(Hero((uint)(77 + i), 1400 + 30 * i, health: 600)));
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        TestAssert.True(four.Count(u => mind.OrdersOf(u.Id) is { Kind: TeamMind.Errand.Defend, Target: 810u }) >= 3, "called home for the inhibitor");
        foreach (var u in four) u.Recalling = true;
        four[0].Recalling = false;
        o.Time += 1.0;
        mind.See(o);
        TestAssert.Equal(810u, mind.OrdersOf(four[0].Id).Target, "those on their way home are counted with him");
    }

    [Check("brain.team-mind-sweeps-its-base")]
    public static void TeamMindSweepsItsBase()
    {
        // Eight of our minions strike the middle turret and all four of ours are there; six of theirs are inside our base, nobody in sight.
        var o = AfterLanes();
        for (var i = 0; i < 8; i++) o.Minions.Add(Minion((uint)(20 + i), Team.Order, 7000 + 20 * i));
        for (var i = 0; i < 6; i++)
        {
            var raider = Minion((uint)(40 + i), Team.Chaos, 300 + 20 * i);
            (raider.Lane, raider.Position) = (0, new Position2(300 + 20 * i, 2000));
            o.Minions.Add(raider);
        }
        var four = o.Allies.Append(o.Self.Unit).ToList();
        foreach (var u in four) Grown(u).Position = new Position2(6500, 0);
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        TestAssert.Equal(1, four.Count(u => mind.OrdersOf(u.Id) is { Kind: TeamMind.Errand.Lane, Lane: 0, Why: "side" }), "one goes home to them");
        TestAssert.Equal(3, four.Count(u => mind.OrdersOf(u.Id).Target == 901u), "the others take the turret");
    }

    [Check("brain.team-mind-ends-the-game")]
    public static void TeamMindEndsTheGame()
    {
        // Five of them come back to a nexus that falls in a few seconds: it is struck to the end.
        var o = AfterLanes();
        foreach (var s in o.Structures) s.Dead = true;
        var nexus = Turret(950, Team.Chaos, 5600);
        (nexus.Kind, nexus.RoleLane, nexus.AttackDamage, nexus.Health, nexus.Targetable) = (UnitKind.Nexus, -1, 0, 60, true);
        o.Structures.Add(nexus);
        for (var i = 0; i < 5; i++) o.Enemies.Add(Hero((uint)(77 + i), 6300 + 40 * i, health: 600));
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        TestAssert.Equal((TeamMind.Errand.Press, "end"), (mind.OrdersOf(Me).Kind, mind.OrdersOf(Me).Why), "the nexus first");
        nexus.Health = 5000;
        var early = new TeamMind(Team.Order, null);
        early.See(o);
        TestAssert.True(early.OrdersOf(Me).Why != "end", "a whole nexus is not, with five defenders against four");
    }

    [Check("brain.walk-grid-goes-round-walls")]
    public static void WalkGridGoesRoundWalls()
    {
        // A wall at x 3000 to 3200 from z -500 to 4000: the way round it is far longer than the straight line.
        var grid = new WalkGrid(p => !(p.X is > 3000 and < 3200 && p.Z < 4000));
        var (from, to) = (new Position2(2000, 1000), new Position2(4200, 1000));
        TestAssert.True(grid.Walk(from, to) > 6000.0, $"round the wall ({grid.Walk(from, to):0})");
        TestAssert.Near(1000.0, grid.Walk(from, new Position2(1000, 1000)), 150.0, "open ground: about the straight line");
        // A route away from a danger on the straight way passes beside it.
        var open = new WalkGrid(_ => true);
        var way = open.Route(new Position2(1000, 1000), new Position2(5000, 1000), p => MinimalBrain.Distance(p, new Position2(3000, 1000)) < 800 ? 20.0 : 1.0, 2000.0);
        TestAssert.True(way is { } at && MinimalBrain.Distance(at, new Position2(3000, 1000)) >= 700.0, $"round the danger ({way})");
    }
}

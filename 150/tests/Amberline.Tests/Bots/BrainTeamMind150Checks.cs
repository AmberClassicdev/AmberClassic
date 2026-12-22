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

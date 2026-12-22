using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>1.0.0.150 (owner, 22 December 2026: the bots' overhaul): the team's plan over the Crystal Scar's five points.</summary>
public static partial class BrainChecks
{
    private static UnitView PointAt(uint id, Team team, double x, double z, double meter) => new()
    {
        Id = id, Kind = UnitKind.Turret, Team = team, Position = new Position2(x, z), Guardian = true, AttackRange = 440, AttackDamage = 150,
        Radius = 100, Health = 1000, MaxHealth = 1000, Meter = meter, RoleLane = -1,
    };

    /// <summary>Five bots by their fountain, the five points in a ring between the two fountains, nobody holding any.</summary>
    private static Observation Scar()
    {
        var o = Rift(hp: 1.0, at: 500);
        o.Map = 8;
        o.Time = 200.0;
        o.OwnFountain = new Position2(0, 0);
        o.EnemyFountain = new Position2(12000, 0);
        o.OwnNexus = o.EnemyNexus = 500.0;
        o.Lanes.Clear();
        o.Structures.Clear();
        for (var i = 0; i < 4; i++) o.Allies.Add(Ally((uint)(60 + i), 400 - 60 * i, 0));
        o.Points.Clear();
        o.Points.Add(PointAt(901, Team.Neutral, 3500, -3000, 0));
        o.Points.Add(PointAt(902, Team.Neutral, 2500, 2500, 0));
        o.Points.Add(PointAt(903, Team.Neutral, 6000, 5000, 0));
        o.Points.Add(PointAt(904, Team.Neutral, 9500, 2500, 0));
        o.Points.Add(PointAt(905, Team.Neutral, 8500, -3000, 0));
        return o;
    }

    private static readonly uint[] ScarBots = [Me, 60, 61, 62, 63];

    [Check("brain.dominion-shares-the-team-over-the-points")]
    public static void DominionSharesTheTeamOverThePoints()
    {
        var o = Scar();
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        var orders = ScarBots.Select(mind.OrdersOf).ToList();
        TestAssert.True(orders.All(x => x.Kind == TeamMind.Errand.Take && x.Target != 0), "every bot has a point to take");
        var points = orders.Select(x => x.Target).Distinct().ToList();
        TestAssert.True(points.Count >= 3, $"they are spread over the points, not one group ({string.Join(",", points)})");
        TestAssert.True(points.Contains(901u) && points.Contains(902u), "the two points nearest to them are among them");
    }

    [Check("brain.dominion-answers-the-point-under-attack")]
    public static void DominionAnswersThePointUnderAttack()
    {
        // Three points held, one of them channelled by a lone enemy: somebody goes back to it, as its keeper.
        var o = Scar();
        o.Time = 400.0;
        o.EnemyChampions.Add("Garen");
        o.Points[0] = PointAt(901, Team.Order, 3500, -3000, 60);
        o.Points[1] = PointAt(902, Team.Order, 2500, 2500, 100);
        o.Points[2] = PointAt(903, Team.Order, 6000, 5000, 100);
        o.Points[3] = PointAt(904, Team.Chaos, 9500, 2500, -100);
        o.Points[4] = PointAt(905, Team.Chaos, 8500, -3000, -100);
        var raider = Hero(77, 3700, health: 700);
        raider.Position = new Position2(3700, -3000);
        raider.Capturing = 901;
        o.Enemies.Add(raider);
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        TestAssert.True(ScarBots.Any(id => mind.OrdersOf(id) is { Target: 901, Kind: TeamMind.Errand.Keep }), "a bot answers the channel on its point");
        TestAssert.False(ScarBots.All(id => mind.OrdersOf(id).Target == 901), "not the whole team for one enemy");
    }

    [Check("brain.dominion-holds-its-share")]
    public static void DominionHoldsItsShare()
    {
        // The same map read again and again, an enemy walking to and fro far from them: nobody is sent back and forth.
        var o = Scar();
        o.EnemyChampions.Add("Garen");
        var foe = Hero(77, 9000, 1000);
        o.Enemies.Add(foe);
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        var first = ScarBots.Select(id => mind.OrdersOf(id).Target).ToList();
        var turned = 0;
        for (var i = 1; i <= 8; i++)
        {
            o.Time += 1.1;
            foe.Position = new Position2(9000 + (i % 2 == 0 ? 300 : 0), 0);
            mind.See(o);
            var now = ScarBots.Select(id => mind.OrdersOf(id).Target).ToList();
            turned += now.Where((target, n) => target != first[n]).Count();
            first = now;
        }
        TestAssert.True(turned <= 2, $"{turned} orders changed in nine seconds of the same map");
    }

    [Check("brain.dominion-keeper-breaks-a-channel")]
    public static void DominionKeeperBreaksAChannel()
    {
        // Alone at its point against one enemy that channels it: it strikes that enemy, since any hit breaks the channel.
        var o = Scar();
        o.Allies.Clear();
        o.Time = 400.0;
        for (var i = 0; i < 5; i++) o.Points[i] = PointAt(o.Points[i].Id, i == 0 ? Team.Order : Team.Chaos, o.Points[i].Position.X, o.Points[i].Position.Z, i == 0 ? 60 : -100);
        o.Self.Unit.Position = new Position2(3400, -3000);
        var raider = Hero(77, 3500, 1000);
        raider.Position = new Position2(3500, -3000);
        raider.Capturing = 901;
        o.Enemies.Add(raider);
        o.EnemyChampions.Add("Garen");
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        TestAssert.Equal(901u, mind.OrdersOf(Me).Target, "it keeps the point it stands on");
        o.Mind = mind;
        var acts = Run(new UtilityBrain(3, NoHand), o);
        TestAssert.True(acts.Any(a => a.Target == 77 && a.Kind is BrainActionKind.Attack or BrainActionKind.Cast), $"it strikes the channeller ({string.Join(" ", acts)})");
    }

    [Check("brain.dominion-guardian-wins-nothing-alone")]
    public static void DominionGuardianWinsNothingAlone()
    {
        // One defender against three under its guardian's shots: once it is dead the guardian no longer strikes who channels, so the fight is lost.
        var guard = TeamMind.Turret(PointAt(901, Team.Order, 0, 0, 100));
        TestAssert.True(guard.Guardian, "a point's guardian");
        var three = Enumerable.Range(0, 3).Select(_ => Fighting()).ToList();
        TestAssert.True(TeamMind.Judge([Fighting(), guard], three) < -0.4, "one against three is lost under the guardian too");
        TestAssert.True(TeamMind.Judge([Fighting(), Fighting(), guard], [Fighting(), Fighting()]) > 0.3, "at even numbers it decides");
    }

    [Check("brain.dominion-leaves-a-lost-point")]
    public static void DominionLeavesALostPoint()
    {
        // Three enemies stand at one point of theirs, the other four are open: nobody goes there alone.
        var o = Scar();
        o.Time = 400.0;
        o.EnemyChampions.AddRange(["Garen", "Annie", "Ashe"]);
        for (var i = 0; i < 3; i++)
        {
            var foe = Hero((uint)(77 + i), 3500 + 60 * i, 1000);
            foe.Position = new Position2(3500 + 60 * i, -3000);
            o.Enemies.Add(foe);
        }
        o.Points[0] = PointAt(901, Team.Chaos, 3500, -3000, -100);
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        var there = ScarBots.Count(id => mind.OrdersOf(id).Target == 901);
        TestAssert.True(there is 0 or >= 3, $"{there} against three");
    }

    [Check("brain.dominion-the-hurt-are-not-on-the-way")]
    public static void DominionTheHurtAreNotOnTheWay()
    {
        // A nearly dead bot beside a point is not the one who takes it: a healthy one is sent though it stands further off.
        var o = Scar();
        o.Allies.RemoveRange(1, 3);
        o.Time = 400.0;
        for (var i = 1; i < 5; i++) o.Points[i] = PointAt(o.Points[i].Id, Team.Order, o.Points[i].Position.X, o.Points[i].Position.Z, 100);
        o.Self.Unit.Position = new Position2(3000, -2600);
        o.Self.Unit.Health = 0.1 * o.Self.Unit.MaxHealth;
        o.Allies[0].Position = new Position2(1800, -1500);
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        TestAssert.Equal(901u, mind.OrdersOf(60).Target, "the healthy one takes the point");
    }
}

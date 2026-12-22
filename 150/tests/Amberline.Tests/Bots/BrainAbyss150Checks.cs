using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>1.0.0.150 (owner, 22 December 2026: the bots' overhaul): the ARAM team plan on hand-built observations.</summary>
public static partial class BrainChecks
{
    /// <summary>ARAM's lane, 10000 long: a hurt mage with the gold of an item, two healthy allies behind, their five heroes dead, their turret at 7500.</summary>
    private static Observation AfterAce(double hp = 0.2, double back = 30.0, bool dead = true)
    {
        var o = Lane(hp: hp, at: 5600);
        o.Time = 700.0;
        o.Map = GameMaps.Tutorial;
        o.Lane.Clear();
        o.Lane.AddRange([new Position2(0, 0), new Position2(5000, 0), new Position2(10000, 0)]);
        o.OwnFountain = new Position2(0, 0);
        o.EnemyFountain = new Position2(10000, 0);
        o.Minions.Clear();
        o.Enemies.Clear();
        o.Structures.Clear();
        o.Allies.Clear();
        o.Allies.Add(Ally(60, 4800, 0));
        o.Allies.Add(Ally(61, 4700, 0));
        o.Self.Unit.MoveSpeed = 340;
        o.Self.Class = ChampionClass.Mage;
        o.Self.Gold = 2000;
        o.Shop = new FakeShop();
        var turret = Turret(900, Team.Chaos, 7500);
        turret.AttackDamage = 200;
        turret.AttackPeriod = 0.83;
        o.Structures.Add(turret);
        o.EnemyChampions.Clear();
        o.EnemyChampions.AddRange(["Annie", "Ashe", "Garen", "Jax", "Sona"]);
        for (uint id = 70; id < 75; id++)
        {
            if (!dead) { o.Enemies.Add(Hero(id, 9900, health: 600)); continue; }
            o.DeadEnemies.Add(id);
            o.EnemyRespawns[id] = back;
        }
        o.EnemiesDead = dead ? 5 : 0;
        return o;
    }

    private static string AbyssTask(Observation now)
    {
        // The five were seen alive a moment before, so that the team knows them.
        var mind = new TeamMind(Team.Order, null);
        var before = AfterAce(dead: false);
        before.Time = now.Time - 20.0;
        mind.See(before);
        now.Mind = mind;
        // Its first trip to the shop gave it its build.
        before.Self.CanShop = true;
        before.Mind = mind;
        var brain = new UtilityBrain(0, NoHand);
        Run(brain, before);
        Run(brain, now);
        return brain.Task;
    }

    [Check("brain.150-aram-dies-to-a-turret-after-an-ace")]
    public static void AramBotDiesToATurretAfterAnAce()
    {
        TestAssert.Equal("execute", AbyssTask(AfterAce()), "hurt, rich, all five dead for 30 s, no minion there: into the turret's shots");
        var wave = AfterAce();
        for (var i = 0; i < 4; i++) wave.Minions.Add(Minion((uint)(20 + i), Team.Order, 6900 + 20 * i));
        TestAssert.False(AbyssTask(wave) == "execute", "not while its minions take the shots");
        TestAssert.False(AbyssTask(AfterAce(back: 0.2)) == "execute", "not when they are back before it is dead");
        TestAssert.False(AbyssTask(AfterAce(hp: 0.8)) == "execute", "not in good health");
        var poor = AfterAce();
        poor.Self.Gold = 500;
        TestAssert.False(AbyssTask(poor) == "execute", "not without the gold of an item");
    }

    [Check("brain.150-aram-own-turret-counts-in-its-reach")]
    public static void AramTurretCountsInItsReach()
    {
        // Two against four beside their own turret: they do not run out at those who stand past its reach.
        Observation Siege(double enemies)
        {
            var o = AfterAce(hp: 1.0, dead: false);
            o.Enemies.Clear();
            o.Allies.RemoveAt(1);
            o.Self.Unit.Position = new Position2(3000, 0);
            o.Allies[0].Position = new Position2(2950, 100);
            var own = Turret(901, Team.Order, 3000);
            own.AttackDamage = 200;
            own.AttackPeriod = 0.83;
            o.Structures.Add(own);
            for (uint id = 70; id < 74; id++) o.Enemies.Add(Hero(id, enemies + 10 * (id - 70), health: 600));
            return o;
        }
        var far = new TeamMind(Team.Order, null);
        far.See(Siege(4100));
        TestAssert.False(far.FightOf(Me).Stance == TeamMind.Stance.Engage, $"past the turret's reach the two stay ({far.FightOf(Me).Stance} {far.FightOf(Me).Edge:0.0})");
        TestAssert.True(far.Cover is null, "and the turret is not counted");
        var near = new TeamMind(Team.Order, null);
        near.See(Siege(3500));
        TestAssert.True(near.Cover is { Id: 901 }, "under it, it is");
    }

    [Check("brain.150-aram-waits-for-its-dead")]
    public static void AramTeamWaitsForItsDead()
    {
        var o = AfterAce(hp: 1.0, dead: false);
        o.Structures.Add(Turret(901, Team.Order, 3000));
        o.Allies.RemoveAt(1);
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        TestAssert.Equal("regroup", mind.OrdersOf(Me).Why, "two up against five alive: they wait");
        TestAssert.True(mind.OrdersOf(Me).Depth <= 0.3, "at their turret");
        var ace = AfterAce(hp: 1.0);
        var won = new TeamMind(Team.Order, null);
        won.See(ace);
        TestAssert.False(won.OrdersOf(Me).Why == "regroup", "nobody alive on the other side: they go");
    }
}

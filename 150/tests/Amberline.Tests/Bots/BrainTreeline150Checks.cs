using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>Owner, 21 December 2026: the Twisted Treeline junglers struggle, the ARAM bots leave the health relics; "use the grid".</summary>
public static partial class BrainChecks
{
    [Check("brain.utility-150-aram-health-relic")]
    public static void AramBotTakesTheHealthRelic()
    {
        Observation Bridge(double hp)
        {
            var o = Lane(hp: hp, at: 3000);
            o.Map = GameMaps.Tutorial;
            o.Relics.Add(new UnitView { Id = 650, Kind = UnitKind.Monster, Team = Team.Neutral, Position = new Position2(2500, 300), Health = 100, MaxHealth = 100 });
            return o;
        }
        string Task(Observation o) { var brain = new UtilityBrain(0, NoHand); Run(brain, o); return brain.Task; }
        TestAssert.Equal("relic", Task(Bridge(0.6)), "hurt, with nobody near: the relic");
        TestAssert.False(Task(Bridge(1.0)) == "relic", "not at full health");
        var shared = Bridge(0.6);
        var worse = Ally(5, 2600, 0);
        worse.Health = 0.2 * worse.MaxHealth;
        shared.Allies.Add(worse);
        TestAssert.False(Task(shared) == "relic", "left to a teammate worse off beside it");
        var guarded = Bridge(0.4);
        guarded.Enemies.Add(Hero(88, 2700, health: 600));
        TestAssert.False(Task(guarded) == "relic", "not one an enemy hero stands on");
    }

    [Check("brain.utility-150-camps-walls-and-return")]
    public static void JunglerReadsWallsAndTimesItsCamps()
    {
        Observation Treeline(double time)
        {
            var o = Rift(hp: 1.0, at: 1000);
            o.Map = GameMaps.TwistedTreeline2012;
            o.Time = time;
            o.Jungler = true;
            o.Self.Unit.MoveSpeed = 340;
            o.Self.Unit.Position = new Position2(2000, 0);
            o.Camps.Add(new CampView { Index = 2, Position = new Position2(2000, -600), Own = true, RespawnDelay = 50, Monsters = [new CampMonster(300, 5, 0, 0.6)] });
            return o;
        }
        double Marked(Observation o)
        {
            var brain = new UtilityBrain(0, NoHand);
            Run(brain, o);
            return brain.Marks.Where(m => m.Camp == 2).Select(m => m.Until).DefaultIfEmpty(0.0).Max();
        }
        TestAssert.True(Marked(Treeline(300)) > 300, "a site in sight with no monster is empty");
        var walled = Treeline(300);
        walled.Walkable = p => p.Z > -200 || p.Z < -400;
        TestAssert.Equal(0.0, Marked(walled), "one behind a wall is not");
        var timed = Treeline(300);
        timed.Camps[0].BackAt = 330;
        TestAssert.Equal(330.0, Marked(timed), "a camp seen falling is back at its time");
        // It walks to it in time, not after another scout: 3 s before its return, 2100 away.
        var soon = Treeline(327);
        soon.Self.Unit.Position = new Position2(2000, 1500);
        soon.Camps[0].BackAt = 330;
        var brain = new UtilityBrain(0, NoHand);
        Run(brain, soon);
        TestAssert.Equal("jungle", brain.Task, "on its way to a camp back as it gets there");
    }

    [Check("brain.utility-150-treeline-camp-order")]
    public static void TreelineJunglerKillsTheSmallOnesFirst()
    {
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        UnitView Beast(uint id, double x, double health) => new()
        {
            Id = id, Kind = UnitKind.Monster, Team = Team.Neutral, Lane = 1, Position = new Position2(x, 100), Health = health, MaxHealth = health,
            AttackDamage = 15, AttackPeriod = 1.6, Radius = 40,
        };
        var o = Rift(hp: 1.0, at: 1000);
        o.Map = GameMaps.TwistedTreeline2012;
        o.Self.Unit.AttackRange = 500;
        o.Monsters.Add(Beast(530, 1100, 600));
        o.Monsters.Add(Beast(531, 1150, 200));
        var pick = (UnitView)typeof(UtilityBrain).GetMethod("CampTarget", Hidden)!.Invoke(null, [o, 1])!;
        TestAssert.Equal(531u, pick.Id, "equal damage: the one that dies first");
        o.Monsters[1] = Beast(531, 1900, 400);
        pick = (UnitView)typeof(UtilityBrain).GetMethod("CampTarget", Hidden)!.Invoke(null, [o, 1])!;
        TestAssert.Equal(530u, pick.Id, "one out of reach waits, unless it is far weaker");
    }

    /// <summary>The whole server: the relics of a bots' ARAM are taken (they are camps of the map's script, which the bots took for jungle monsters).</summary>
    [Check("brain.150-aram-bots-take-health-relics", Serial = true, TimeoutSeconds = 900)]
    public static void AramBotsTakeHealthRelics()
    {
        var root = Path.Combine(Path.GetTempPath(), "amberline-aram-relics-" + Guid.NewGuid().ToString("N"));
        var taken = false;
        Entity? relic = null;
        try
        {
            Amberline.Tools.Diagnostics.HeadlessMatch.Run(new Amberline.Tools.Diagnostics.HeadlessMatchOptions(9, root, 9.0)
            {
                MapId = GameMaps.Tutorial,
                GameMode = GameMaps.AramMode,
                Brain = "utility",
                OnStep = runtime =>
                {
                    relic ??= runtime.World.Entities.Values.FirstOrDefault(unit => unit.Alive && unit.Name == "OdinShieldRelic");
                    taken = relic is { Alive: false };
                },
                StopWhen = () => taken,
            });
            TestAssert.True(taken, "a bot takes a health relic within nine minutes");
        }
        finally
        {
            GameMaps.AramMatch = false;
            try { Directory.Delete(root, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    [Check("brain.utility-150-treeline-structure-lanes")]
    public static void TreelineStructuresBelongToTheirLane()
    {
        // Map 10's own places, and the two lanes in short.
        List<Position2> top = [new(2981, 7283), new(2136, 9264), new(4427, 9726), new(10995, 9728), new(13291, 9261), new(12380, 7290)];
        List<Position2> bottom = [new(2981, 7283), new(2130, 5241), new(4646, 4718), new(10776, 4715), new(13298, 5259), new(12380, 7290)];
        int? Of(EntityKind kind, TurretTier? tier, double x, double z) => BrainSeats.LaneOnTreeline(kind, tier, new Position2(x, z), top, bottom);
        TestAssert.Equal(0, Of(EntityKind.Turret, TurretTier.Inhibitor, 2136, 9264), "Order's top inhibitor turret (C_06)");
        TestAssert.Equal(2, Of(EntityKind.Turret, TurretTier.Inhibitor, 2130, 5241), "Order's bottom inhibitor turret (C_07)");
        TestAssert.Equal(2, Of(EntityKind.Turret, TurretTier.Outer, 10776, 4715), "Chaos's bottom outer turret");
        TestAssert.Equal(0, Of(EntityKind.Inhibitor, null, 13285, 8408), "Chaos's top inhibitor");
        TestAssert.Equal(-1, Of(EntityKind.Turret, TurretTier.Nexus, 2408, 7289), "a nexus turret is the base's");
        TestAssert.Equal(-1, Of(EntityKind.Turret, TurretTier.Fountain, 1060, 7298), "so is the fountain's");
        TestAssert.Equal(-1, Of(EntityKind.Nexus, null, 12380, 7290), "and the nexus");
    }

    [Check("brain.team-150-fountain-turret-and-seen-health")]
    public static void TheTeamLeavesTheFountainTurretAndRemembersATurretsHealth()
    {
        Observation Open(double time)
        {
            var o = Rift(hp: 1.0, at: 9000);
            o.Time = time;
            o.Allies.Add(Ally(2, 9000, 100));
            o.Allies.Add(Ally(3, 9000, -100));
            var fountain = Turret(901, Team.Chaos, 10400);
            (fountain.Shrine, fountain.Health, fountain.MaxHealth) = (true, 9999, 9999);
            o.Structures.Add(fountain);
            o.Structures.Add(new UnitView { Id = 902, Kind = UnitKind.Nexus, Team = Team.Chaos, Position = new Position2(10000, 0), Health = 5000, MaxHealth = 5000 });
            return o;
        }
        var mind = new TeamMind(Team.Order, null);
        mind.See(Open(1500));
        TestAssert.Equal(902u, mind.OrdersOf(2).Target, "with the base's turrets down, the nexus, never the fountain's turret");

        Observation Siege(double time, bool seen)
        {
            var o = Rift(hp: 1.0, at: 3000);
            o.Time = time;
            var turret = Turret(903, Team.Chaos, 7000);
            turret.RoleLane = 1;
            turret.Visible = seen;
            if (seen) turret.Health = 400;
            o.Structures.Add(turret);
            return o;
        }
        mind = new TeamMind(Team.Order, null);
        var fresh = Siege(100, seen: false);
        mind.See(fresh);
        TestAssert.Equal(1300.0, fresh.Structures[0].Health, "one never seen is taken for whole");
        mind.See(Siege(101, seen: true));
        var hidden = Siege(102, seen: false);
        mind.See(hidden);
        TestAssert.Equal(400.0, hidden.Structures[0].Health, "out of sight it keeps the health it was last seen with");
    }

    [Check("brain.team-150-treeline-shares-the-altars")]
    public static void TheTeamSendsOneBotToEachAltar()
    {
        Observation Map10(double time, bool foes = false)
        {
            var o = Rift(hp: 1.0, at: 3000);
            o.Map = GameMaps.TwistedTreeline2012;
            o.Time = time;
            o.Lanes.Clear();
            o.SideLanes[0] = [new(0, 3000), new(10000, 3000)];
            o.SideLanes[2] = [new(0, -3000), new(10000, -3000)];
            o.Self.Unit.Position = new Position2(3000, 2500);
            o.Allies.Add(Ally(2, 3000, -2500));
            var jungler = Ally(3, 3500, 900);
            jungler.Jungler = true;
            o.Allies.Add(jungler);
            o.Altars.Add(new AltarView { Index = 0, Position = new Position2(3500, 0), LockedUntil = 120 });
            if (foes) { o.Enemies.Add(Hero(88, 3600, health: 2500)); o.Enemies.Add(Hero(89, 3700, health: 2500)); }
            return o;
        }
        int[] Sent(Observation o)
        {
            var mind = new TeamMind(Team.Order, null);
            mind.See(o);
            return [.. new uint[] { Me, 2, 3 }.Select(mind.AltarOf)];
        }
        TestAssert.True(Sent(Map10(300)).SequenceEqual([-1, -1, 0]), "the jungler beside it, and nobody else");
        TestAssert.True(Sent(Map10(60)).All(a => a < 0), "nobody long before it opens");
        TestAssert.True(Sent(Map10(300, foes: true)).All(a => a < 0), "nobody into a fight that is lost");
        // The laner whose own turret has a wave of theirs at it clears the wave.
        var wave = Map10(700);
        wave.Allies.RemoveAt(1);
        TestAssert.True(Sent(wave).Contains(0), "a laner goes for it with a quiet lane");
        foreach (var (id, z) in new[] { (971u, 2500.0), (972u, -2500.0) })
        {
            var turret = Turret(id, Team.Order, 2500);
            turret.Position = new Position2(2500, z);
            wave.Structures.Add(turret);
            for (var i = 0u; i < 3; i++)
                wave.Minions.Add(new UnitView { Id = id * 10 + i, Kind = UnitKind.Minion, Team = Team.Chaos, Position = new Position2(3000, z), Health = 400, MaxHealth = 400 });
        }
        TestAssert.True(Sent(wave).All(a => a < 0), "not with their wave at his turret");
        var ours = Map10(300);
        ours.Altars[0].Owner = Team.Order;
        TestAssert.True(Sent(ours).All(a => a < 0), "nobody to their own");
        var person = Map10(300);
        person.Allies[0].Player = true;
        person.Allies[0].Position = new Position2(3500, 100);
        TestAssert.True(Sent(person).All(a => a < 0), "a person on it takes it");
    }

    [Check("brain.team-150-treeline-comes-home-and-keeps-its-siege")]
    public static void TheTeamComesHomeToAnOpenBaseAndKeepsItsLane()
    {
        // Two lanes, each with one turret of theirs; one inhibitor of ours down or not; two of them on their way to our nexus.
        Observation Map10(double time, bool open, bool coming, double top, double bottom)
        {
            var o = Rift(hp: 1.0, at: 7000);
            o.Map = GameMaps.TwistedTreeline2012;
            o.Time = time;
            o.Lanes.Clear();
            o.SideLanes[0] = [new(0, 3000), new(10000, 3000)];
            o.SideLanes[2] = [new(0, -3000), new(10000, -3000)];
            o.Self.Unit.Position = new Position2(5000, 0);
            o.Allies.Add(Ally(2, 5000, 100));
            o.Allies.Add(Ally(3, 5000, -100));
            foreach (var (id, lane, z, health) in new[] { (901u, 0, 3000.0, top), (902u, 2, -3000.0, bottom) })
            {
                var turret = Turret(id, Team.Chaos, 7000);
                (turret.Position, turret.RoleLane, turret.Visible, turret.Health) = (new Position2(7000, z), lane, true, health);
                o.Structures.Add(turret);
            }
            o.Structures.Add(new UnitView { Id = 903, Kind = UnitKind.Nexus, Team = Team.Order, Position = new Position2(0, 0), Health = 5000, MaxHealth = 5000 });
            o.Structures.Add(new UnitView { Id = 904, Kind = UnitKind.Inhibitor, Team = Team.Order, Position = new Position2(500, 3000), RoleLane = 0, Dead = open, Health = 3000, MaxHealth = 3000 });
            if (coming) { o.Enemies.Add(Hero(88, 2600, health: 600)); o.Enemies.Add(Hero(89, 2700, health: 600)); }
            return o;
        }
        var mind = new TeamMind(Team.Order, null);
        mind.See(Map10(1200, open: true, coming: true, 1300, 1300));
        TestAssert.True(mind.AllHome, "two of them near an open base call everyone");
        TestAssert.True(new uint[] { Me, 2, 3 }.All(id => mind.OrdersOf(id).Kind == TeamMind.Errand.Defend), "all three defend it");
        mind = new TeamMind(Team.Order, null);
        mind.See(Map10(1200, open: false, coming: true, 1300, 1300));
        TestAssert.False(mind.AllHome, "not while the inhibitors stand");

        // The one alone in their open base, its nexus nearly down: he finishes it, the two others come home.
        var race = Map10(1200, open: true, coming: true, 1300, 1300);
        race.Structures.Add(new UnitView { Id = 905, Kind = UnitKind.Nexus, Team = Team.Chaos, Position = new Position2(10000, 0), Visible = true, Health = 200, MaxHealth = 5000 });
        race.Structures.Add(new UnitView { Id = 906, Kind = UnitKind.Inhibitor, Team = Team.Chaos, Position = new Position2(9500, 3000), RoleLane = 0, Dead = true, Health = 3000, MaxHealth = 3000 });
        race.Allies[0].Position = new Position2(9500, 0);
        mind = new TeamMind(Team.Order, null);
        mind.See(race);
        TestAssert.False(mind.OrdersOf(2).Kind == TeamMind.Errand.Defend, "he stays and ends the game");
        TestAssert.True(mind.OrdersOf(3).Kind == TeamMind.Errand.Defend, "the others defend");

        // The bottom turret is the weaker one; a top turret struck a little lower does not turn the team round.
        mind = new TeamMind(Team.Order, null);
        var lanes = new HashSet<int>();
        for (var second = 0; second < 20; second++)
        {
            mind.See(Map10(1200 + second, open: false, coming: false, second < 5 ? 1300 : 700, 800));
            lanes.Add(mind.SiegeLaneNow);
        }
        TestAssert.True(lanes.SetEquals([2]), $"it keeps the bottom lane ({string.Join(",", lanes)})");
        mind.See(Map10(1300, open: false, coming: false, 700, 800));
        TestAssert.Equal(0, mind.SiegeLaneNow, "after a minute without progress it takes the weaker one");
    }
}

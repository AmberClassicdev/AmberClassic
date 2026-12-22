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
}

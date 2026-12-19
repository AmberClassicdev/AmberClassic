using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Sessions;
using Amberline.Simulation.Ai;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Maps;
using Amberline.Simulation.Neutral;

namespace Amberline.Tests;

/// <summary>
/// 150 cartes: the new Twisted Treeline (LEVELS/Map10, GameMaps.TwistedTreeline2012 = 10, patch notes V1.0.0.150). The map sets up
/// from its shipped files as Map4 does (<see cref="MapLayout.FromScene"/>, the Map10 LevelScript's CreateLevelProps rows, the Map10
/// NeutralMinionSpawn camps and the Map10 rule files); its altars, speed shrine and champion aura are <see cref="TwistedTreelineScript"/>.
/// </summary>
public static class Map10TreelineChecks
{
    [Check("map10.layout-matches-scene")]
    public static void NewTreelineLayoutIsItsShippedScene()
    {
        var map10 = GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012);
        TestAssert.Equal("Map10", map10.MapName, "map 10 reads LEVELS/Map10");
        var layout = MapLayout.For(map10);

        // Map10 CreateLevelProps: the same twelve CreateChildTurret rows (names, characters TT_*Turret1-4, tower and lane ids) as Map4.
        var turrets = new (string Name, Team Team, TurretTier Tier)[]
        {
            ("Turret_T1_C_01", Team.Order, TurretTier.Nexus), ("Turret_T1_C_06", Team.Order, TurretTier.Inhibitor),
            ("Turret_T1_C_07", Team.Order, TurretTier.Inhibitor), ("Turret_T1_L_02", Team.Order, TurretTier.Inner),
            ("Turret_T1_R_02", Team.Order, TurretTier.Inner), ("Turret_OrderTurretShrine", Team.Order, TurretTier.Fountain),
            ("Turret_T2_C_01", Team.Chaos, TurretTier.Nexus), ("Turret_T2_L_01", Team.Chaos, TurretTier.Inhibitor),
            ("Turret_T2_L_02", Team.Chaos, TurretTier.Inner), ("Turret_T2_R_01", Team.Chaos, TurretTier.Inhibitor),
            ("Turret_T2_R_02", Team.Chaos, TurretTier.Inner), ("Turret_ChaosTurretShrine", Team.Chaos, TurretTier.Fountain),
        };
        TestAssert.Equal(turrets.Length, layout.Turrets.Count, "Map10's CreateLevelProps creates twelve turrets: "
            + string.Join(",", layout.Turrets.Select(turret => turret.Name)));
        for (var index = 0; index < turrets.Length; index++)
        {
            var (name, team, tier) = turrets[index];
            var turret = layout.Turrets[index];
            TestAssert.Equal(name, turret.Name, $"turret {index}");
            TestAssert.Equal(team, turret.Team, name + " team");
            TestAssert.Equal(tier, turret.Tier, name + " tier");
            // Order holds the West half of the 15 000-unit map, Chaos the East.
            TestAssert.True(team == Team.Order ? turret.Position.X < 7700.0 : turret.Position.X > 7700.0, $"{name} on its side ({turret.Position})");
        }
        var rows = MapScriptData.TurretsFor(map10);
        TestAssert.Equal("TT_OrderTurret1,TT_OrderTurret2,TT_ChaosTurret1,TT_ChaosTurret2,TT_OrderTurret1,TT_OrderTurret2,TT_ChaosTurret1,"
            + "TT_ChaosTurret2,TT_OrderTurret3,TT_ChaosTurret3,TT_OrderTurret4,TT_ChaosTurret4",
            string.Join(",", rows.Select(row => row.Character)), "Map10's turret characters are the TT_* records");
        TestAssert.Equal("Turret_T1_C_06", LevelScriptHost.TurretName(rows, Team.Order, 2, 1), "Map10 Order left BACK_TOWER");
        TestAssert.Equal("Turret_T2_R_02", LevelScriptHost.TurretName(rows, Team.Chaos, 0, 2), "Map10 Chaos right MIDDLE_TOWER");
        TestAssert.True(LevelScriptHost.TurretName(rows, Team.Order, 1, 1) is null, "Map10 has no centre lane");

        // Two HQs, four barracks (one per lane and team), bar_MaxHP 3000 (Map10 Constants.var), the spawns at the fountains.
        TestAssert.Equal("HQ_T1,HQ_T2", string.Join(",", layout.Nexuses.Select(nexus => nexus.Name)), "Map10 HQs");
        TestAssert.Equal(4, layout.Inhibitors.Count, "four barracks: " + string.Join(",", layout.Inhibitors.Select(inhibitor => inhibitor.Name)));
        foreach (var inhibitor in layout.Inhibitors)
            TestAssert.Near(3000.0, inhibitor.MaxHealth, 1e-9, inhibitor.Name + " Constants.var bar_MaxHP");
        TestAssert.True(layout.TeamSpawn(Team.Order).X < layout.Nexuses[0].Position.X, "the Order spawn is behind its HQ");
        TestAssert.True(layout.TeamSpawn(Team.Chaos).X > layout.Nexuses[1].Position.X, "the Chaos spawn is behind its HQ");

        // Every building keyed by the CRC of its name carries the client's spelling (Map10 scene/room.dsc).
        var dsc = Directory.EnumerateFiles(map10.Under("LEVELS", "Map10"), "room.dsc", SearchOption.AllDirectories).Single();
        var listed = File.ReadAllLines(dsc).Where(line => line.Trim().Length > 0)
            .Select(line => Path.GetFileNameWithoutExtension(line.Trim().Split(' ')[0])).ToHashSet(StringComparer.Ordinal);
        foreach (var name in new[] { layout.ShopName(Team.Order), layout.ShopName(Team.Chaos) }
                     .Concat(layout.Nexuses.Select(nexus => nexus.Name)).Concat(layout.Inhibitors.Select(inhibitor => inhibitor.Name)))
            TestAssert.True(listed.Contains(name), $"{name} is the client's spelling (room.dsc)");

        // The altars and the speed shrine stand on the floor between the lanes (room.nvr structure_shrine_base_02 / structure_speed_shrine).
        var grid = NavigationGrid.Load(map10, new NavigationGridSettings { Turrets = layout.Turrets, Structures = layout.StructureStamps });
        foreach (var (label, at) in new[] { ("West altar", TwistedTreelineScript.WestAltar), ("East altar", TwistedTreelineScript.EastAltar) })
        {
            var reachable = 0;
            for (var angle = 0; angle < 360; angle += 30)
            {
                var edge = new Position2(at.X + Math.Cos(angle * Math.PI / 180.0) * 250.0, at.Z + Math.Sin(angle * Math.PI / 180.0) * 250.0);
                if (grid.IsMovementWalkable(edge)) reachable++;
            }
            TestAssert.True(reachable >= 4, $"{label} can be stood on within the capture radius ({reachable}/12 points walkable)");
        }
        TestAssert.True(TwistedTreelineScript.WestAltar.X < 7700.0 && TwistedTreelineScript.EastAltar.X > 7700.0, "one altar per half");
    }

    /// <summary>
    /// Map10 LevelScript: INITIAL_TIME_TO_SPAWN 75 (the first wave at 1:15, Map4 90), the cannon and upgrade timers of Map4, and the
    /// Map10 rule files (DeathTimes, ExpCurve, Mission, Items, Constants.var) are the ones the server reads for map 10.
    /// </summary>
    [Check("map10.waves-and-rule-files")]
    public static void NewTreelineWavesAndRuleFiles()
    {
        var map10 = GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012);
        var data = new GameData(map10);
        var errors = new List<string>();
        var level = new LevelScriptHost(new WorldState(), new AiScriptCatalog(map10))
        {
            OnError = failure => errors.Add(failure.Hook + ": " + failure.Message),
            TotalTeamMinionsSpawned = _ => 0,
        };
        level.OnLevelInit(0.0);
        TestAssert.Equal(0, errors.Count, "Map10 OnLevelInit raises nothing: " + string.Join("; ", errors));
        TestAssert.Near(75.0, level.FirstSpawnSeconds, 1e-9, "Map10 INITIAL_TIME_TO_SPAWN");
        TestAssert.Near(85.0, NeutralDefinitions.InitialSpawnSecondsFor(75.0), 1e-9, "the camps follow the first wave by 10 s");
        TestAssert.Near(100.0, NeutralDefinitions.InitialSpawnSecondsFor(90.0), 1e-9, "Map1/Map4 camps still at 100 s");

        // Map10 Constants.var differs from Map4's: 825 starting gold, 7.5 ambient gold, 14.2 % fountain regeneration, 0.6 unit-to-building.
        var constants = data.LevelConstants.Values;
        TestAssert.Near(825.0, constants["ai_StartingGold"], 1e-9, "Map10 ai_StartingGold");
        TestAssert.Near(7.5, constants["ai_AmbientGoldAmount"], 1e-9, "Map10 ai_AmbientGoldAmount");
        TestAssert.Near(0.142, constants["sp_HealthRegenPercent"], 1e-9, "Map10 sp_HealthRegenPercent");
        TestAssert.Near(3000.0, constants["bar_MaxHP"], 1e-9, "Map10 bar_MaxHP");
        TestAssert.Near(0.6, data.LevelConstants.DamageRatios.UnitToBuilding, 1e-9, "Map10 dr_UnitToBuilding");
        TestAssert.Near(475.0, new GameData(GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline)).LevelConstants.Values["ai_StartingGold"], 1e-9,
            "Map4 keeps its own 475");

        // DeathTimes, ExpCurve, Mission and Items load from LEVELS/Map10, which ships its own tables (not Map4's): death 12 s at level 1
        // to 43 s at 18, the scaling from 17:00 capped at +50 %, the 2012 XP curve (300 to level 2), the 3v3 shares, and its own
        // unpurchasable list (the Summoner's Rift-only items, Oracle's and the pots and wards of the old tables are not sold).
        var progression = MapProgressionRules.Load(map10);
        TestAssert.Equal("12,13,14,15,17,19,21,23,25,27,29,31,33,35,37,39,41,43",
            string.Join(",", Enumerable.Range(1, 18).Select(progression.BaseDeathTime)), "Map10 DeathTimes per level");
        TestAssert.Near(1020.0, progression.ScalingStart, 1e-9, "Map10 DeathTimes scaling start");
        TestAssert.Near(1.5, progression.ScalingCap, 1e-9, "Map10 DeathTimes scaling cap");
        TestAssert.Equal("0,300,700,1300,1875,2525,3250,4050,4925,5875,6900,8015,9220,10525,12055,13935,16290,19245",
            string.Join(",", Enumerable.Range(1, 18).Select(progression.ExperienceThreshold)), "Map10 ExpCurve");
        TestAssert.Near(75.0, progression.SharedUnitExperience(100.0, 2), 1e-9, "Map10 Mission two-way share");
        var map4 = MapProgressionRules.Load(GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline));
        TestAssert.Near(480.0, map4.ScalingStart, 1e-9, "Map4 keeps its own DeathTimes");
        var items = MapItemRules.Load(map10);
        TestAssert.False(items.UseExplicitItemInclusion, "Map10 sells by exclusion");
        foreach (var id in new[] { 1060, 2037, 2042, 3023, 3072, 3089, 3186 })
            TestAssert.True(items.UnpurchasableItemIds.Contains(id), $"Map10 Items.inibin lists {id} as unpurchasable");
        TestAssert.False(MapItemRules.Load(GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline)).UnpurchasableItemIds.Contains(3072),
            "Map4's list is its own");
        foreach (var file in new[] { "DeathTimes.inibin", "ExpCurve.inibin", "Mission.inibin", "Items.inibin", "Constants.var" })
            TestAssert.True(File.Exists(map10.Under("LEVELS", "Map10", file)), "Map10 ships " + file);
    }

    /// <summary>
    /// Map10 NeutralMinionSpawn: seven camps (wraiths, golems, wolves on each side, Vilemaw). GroupDelaySpawnTime 15 (Vilemaw 515) and
    /// GroupsRespawnTime 50 (Vilemaw 300) after the first-spawn base INITIAL_TIME_TO_SPAWN + 10 = 85 s: camps at 1:40 and every 50 s,
    /// Vilemaw at 10:00 and 5:00 after each kill (wiki "Twisted Treeline" 2012: camps 50 s, Vilemaw 10:00 / 5:00).
    /// </summary>
    [Check("map10.camps-and-timers")]
    public static void NewTreelineCampsAndTimers()
    {
        var map10 = GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012);
        var camps = NeutralDefinitions.CampsFor(map10);
        var expected = new (int Camp, string Group, double Delay, double Respawn, int Level)[]
        {
            (1, "TT_NWraith,TT_NWraith2,TT_NWraith2", 15, 50, 1), (2, "TT_NGolem,TT_NGolem2", 15, 50, 1), (3, "TT_NWolf,TT_NWolf2,TT_NWolf2", 15, 50, 1),
            (4, "TT_NWraith,TT_NWraith2,TT_NWraith2", 15, 50, 1), (5, "TT_NGolem,TT_NGolem2", 15, 50, 1), (6, "TT_NWolf,TT_NWolf2,TT_NWolf2", 15, 50, 1),
            (7, "TT_Spiderboss", 515, 300, 2),
        };
        TestAssert.Equal(expected.Length, camps.Count, "Map10's seven camps");
        foreach (var (camp, group, delay, respawn, campLevel) in expected)
        {
            var definition = camps[camp];
            TestAssert.Equal(group, string.Join(",", definition.Roster), $"camp {camp} group");
            TestAssert.Near(delay, definition.InitialDelay, 1e-9, $"camp {camp} GroupDelaySpawnTime");
            TestAssert.Near(respawn, definition.RespawnDelay, 1e-9, $"camp {camp} GroupsRespawnTime");
            TestAssert.Equal(campLevel, definition.Level, $"camp {camp} CampLevel");
        }

        var layout = MapLayout.For(map10);
        var grid = NavigationGrid.Load(map10, new NavigationGridSettings { Turrets = layout.Turrets, Structures = layout.StructureStamps });
        var world = new WorldState();
        var packets = new List<PlaintextPacket>();
        var sink = new ProtocolNeutralPacketSink(packets.Add, new ReplicationSyncCounter(), world.Allocate,
            new NavigationBounds(grid.MinX, grid.MaxX, grid.MinZ, grid.MaxZ), (x, z) => grid.HeightAt(new Position2(x, z)));
        var scheduler = new JungleScheduler(world, new GameData(map10), sink, navigation: grid);
        var errors = new List<string>();
        scheduler.LevelScript.OnError = failure => errors.Add(failure.Hook + ": " + failure.Message);
        scheduler.Start();
        scheduler.Tick(99.0);
        TestAssert.Equal(0, Enumerable.Range(1, 7).Sum(camp => scheduler.MembersForCamp(camp).Count), "nothing before 1:40");
        scheduler.Tick(100.5);
        for (var camp = 1; camp <= 6; camp++)
            TestAssert.True(scheduler.MembersForCamp(camp).Count > 0, $"camp {camp} up at 1:40");
        TestAssert.Equal(0, Alive(scheduler, 7), "Vilemaw not before 10:00");
        scheduler.Tick(599.0);
        TestAssert.Equal(0, Alive(scheduler, 7), "Vilemaw still not at 9:59");
        scheduler.Tick(600.5);
        var vilemaw = scheduler.MembersForCamp(7).Single();
        TestAssert.Equal("TT_Spiderboss", vilemaw.Name, "Vilemaw at 10:00");

        // A camp respawns 50 s after it is cleared, Vilemaw 300 s.
        foreach (var camp in new[] { 1, 7 })
        {
            foreach (var member in scheduler.MembersForCamp(camp).ToArray())
            {
                member.Entity.Alive = false;
                member.Entity.Health = 0.0;
                scheduler.OnDeath(member.Entity, 700.0);
            }
            TestAssert.Near(camp == 7 ? 1000.0 : 750.0, scheduler.Camps[camp].NextSpawnAt ?? double.NaN, 1e-6, $"camp {camp} respawn");
        }
        scheduler.Tick(749.0);
        TestAssert.Equal(0, Alive(scheduler, 1), "camp 1 still down at 749 s");
        scheduler.Tick(750.5);
        TestAssert.True(Alive(scheduler, 1) > 0, "camp 1 back 50 s later");
        scheduler.Tick(999.0);
        TestAssert.Equal(0, Alive(scheduler, 7), "Vilemaw down until 5:00 later");
        scheduler.Tick(1000.5);
        TestAssert.Equal(1, Alive(scheduler, 7), "Vilemaw back 5:00 later");
        TestAssert.Equal(0, errors.Count, "Map10's camp scripts raise nothing: " + string.Join("; ", errors));
    }

    /// <summary>
    /// Vilemaw's shipped record (TT_Spiderboss.inibin, 150): armour 35, magic resist 30, 1200 range, rooted; and its 150 scripts load.
    /// </summary>
    [Check("map10.vilemaw-record-and-scripts")]
    public static void VilemawRecordAndScripts()
    {
        var data = new GameData(GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012));
        var boss = data.Champion("TT_Spiderboss");
        TestAssert.Near(35.0, boss.Armor, 1e-9, "Vilemaw armour");
        TestAssert.Near(30.0, boss.SpellBlock, 1e-9, "Vilemaw magic resist");
        TestAssert.Near(1200.0, boss.AttackRange, 1e-9, "Vilemaw range");
        TestAssert.Near(0.0, boss.MoveSpeed, 1e-9, "Vilemaw does not move");
        TestAssert.Near(190.0, boss.GlobalGoldGivenOnDeath, 1e-9, "Vilemaw's global gold");
        var root = GameDataPaths.AuthoredRoot;
        TestAssert.True(root is not null, "the authored scripts root is located");
        foreach (var name in new[]
                 {
                     "Spells/TreelineMasterBuff.lua", "Spells/TreelineMasterBuffT1Left.lua", "Spells/TreelineMasterBuffT1Right.lua",
                     "Spells/TreelineMasterBuffT2.lua", "Spells/TT_BossBuff.lua", "Spells/TT_SpiderbossAttackDebuff.lua",
                     "Spells/TT_SpiderbossApplicator.lua", "Spells/TT_SpeedShrine_Aura.lua", "Spells/TT_SpeedShrine_Buff.lua",
                     "Characters/CharScriptTT_Spiderboss.lua", "Characters/CharScriptTT_SpeedShrine.lua",
                     "Characters/CharScriptTT_Buffplat_L.lua", "Characters/CharScriptTT_Buffplat_R.lua",
                 })
            TestAssert.True(File.Exists(Path.Combine(root!, name)), "150/scripts/" + name);
    }

    /// <summary>
    /// The Shadow Altars (wiki "Altar", 2012-11-12; V1.0.0.151 notes "unlock at 3:00 minutes instead of 2:00"): locked until 2:00, taken by
    /// standing on one alone ~8 s, sealed 90 s after a capture, the capture halted while an opponent stands on it and decaying at the same
    /// rate when the capturers leave; one altar gives TreelineMasterBuffT1Left/Right, both TreelineMasterBuffT2, every champion carries
    /// TreelineMasterBuff (the map's mana regeneration).
    /// </summary>
    [Check("map10.altars-capture-lock-and-tiers", Serial = true, TimeoutSeconds = 300)] // Serial: the match reads the process's map.
    public static void AltarsCaptureLockAndTiers()
    {
        var map10 = GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012);
        GameData.ConfigureDefault(map10);
        try
        {
            SessionParticipantDefinition[] roster =
            [
                new(1, 0, "Order", "Annie", Team.Order), new(2, 1, "Chaos", "Annie", Team.Chaos),
            ];
            using var runtime = MatchRuntime.CreateProduction(NavigationGrid.Load(map10), GameData.Default,
                readySettleSeconds: 0.0, roster: roster, mapId: GameMaps.TwistedTreeline2012);
            runtime.World.Clock.SetVirtual(0.0);
            runtime.Session.CreateWorld();
            for (var index = 0; index < roster.Length; index++)
            {
                var connection = 100L + index;
                TestAssert.True(runtime.Session.Authenticate(connection, runtime.Session.BuildKeyCheck(roster[index].PlayerId)) is not null, "authenticate");
                runtime.Session.Spawn(connection);
                TestAssert.True(runtime.Session.MarkReady(connection), "ready");
            }
            runtime.Session.RunSchedulers();
            TestAssert.True(runtime.Session.Started, "the map 10 match starts");
            var driver = runtime.Dependencies.Simulation as ProductionSimulationDriver;
            var script = driver?.MapScript?.Target as TwistedTreelineScript;
            TestAssert.True(script is not null, "map 10 runs TwistedTreelineScript");
            var heroes = runtime.Session.Participants.Select(participant => participant.Hero!).ToList();
            var order = heroes.Single(hero => hero.Team == Team.Order);
            var chaos = heroes.Single(hero => hero.Team == Team.Chaos);
            var orderHome = order.Position;
            var chaosHome = chaos.Position;
            var west = script!.Altars[0];
            var east = script.Altars[1];
            var now = 1.0;
            void Run(double until)
            {
                for (; now < until - 1e-9; now = Math.Round(now + 0.25, 6)) script.Tick(now);
                script.Tick(now);
            }

            Run(2.0);
            TestAssert.True(west.Unit is { ChampionName: "TT_Buffplat_L" } && east.Unit is { ChampionName: "TT_Buffplat_R" }, "both altars spawned");
            TestAssert.True(script.Shrine is { ChampionName: "TT_SpeedShrine" }, "the speed shrine spawned");
            foreach (var hero in heroes)
            {
                TestAssert.True(Has(hero, "TreelineMasterBuff"), hero.Team + " carries TreelineMasterBuff");
                TestAssert.True(Has(hero, "TreelineMasterBuffT0"), hero.Team + " starts at tier 0");
            }

            // Locked until 2:00.
            order.Position = TwistedTreelineScript.WestAltar;
            Run(119.0);
            TestAssert.Equal(Team.Neutral, west.Owner, "no capture before 2:00");
            TestAssert.Near(0.0, west.Progress, 1e-9, "no progress before 2:00");

            // ~8 s alone on it.
            Run(127.0);
            TestAssert.Equal(Team.Neutral, west.Owner, "7 s is not enough");
            Run(128.5);
            TestAssert.Equal(Team.Order, west.Owner, "Order takes the West altar in 8 s");
            TestAssert.True(west.LockedUntil > 217.0 && west.LockedUntil < 219.0, $"sealed 90 s ({west.LockedUntil})");
            Run(129.0);
            TestAssert.True(Has(order, "TreelineMasterBuffT1Left") && !Has(order, "TreelineMasterBuffT0"), "Order is at tier 1 (left)");
            TestAssert.True(Has(chaos, "TreelineMasterBuffT0"), "Chaos stays at tier 0");

            // Sealed: Chaos cannot take it back for 90 s.
            order.Position = orderHome;
            chaos.Position = TwistedTreelineScript.WestAltar;
            Run(210.0);
            TestAssert.Equal(Team.Order, west.Owner, "sealed altar");
            TestAssert.Near(0.0, west.Progress, 1e-9, "no progress while sealed");
            Run(west.LockedUntil + 8.5);
            TestAssert.Equal(Team.Chaos, west.Owner, "Chaos takes it once unsealed");
            Run(now + 0.5);
            TestAssert.True(Has(order, "TreelineMasterBuffT0") && !Has(order, "TreelineMasterBuffT1Left"), "Order back to tier 0");
            TestAssert.True(Has(chaos, "TreelineMasterBuffT1Left"), "Chaos at tier 1 (left)");

            // East: Chaos starts, Order contests (paused), Chaos leaves (decays at the same rate).
            chaos.Position = TwistedTreelineScript.EastAltar;
            var start = now;
            Run(start + 4.0);
            TestAssert.Near(0.5, east.Progress, 0.05, "half-way after 4 s");
            order.Position = TwistedTreelineScript.EastAltar;
            Run(start + 8.0);
            TestAssert.Near(0.5, east.Progress, 0.05, "contested: the capture pauses");
            TestAssert.Equal(Team.Neutral, east.Owner, "contested: not taken");
            chaos.Position = chaosHome;
            order.Position = orderHome;
            Run(start + 10.0);
            TestAssert.Near(0.25, east.Progress, 0.05, "left alone: it decays at the capture rate");
            chaos.Position = TwistedTreelineScript.EastAltar;
            Run(start + 17.0);
            TestAssert.Equal(Team.Chaos, east.Owner, "Chaos completes the capture");
            Run(now + 0.5);
            TestAssert.True(Has(chaos, "TreelineMasterBuffT2") && !Has(chaos, "TreelineMasterBuffT1Left"), "both altars: tier 2");
            TestAssert.True(Has(order, "TreelineMasterBuffT0"), "Order holds none");
        }
        finally
        {
            GameData.ConfigureDefault(GameDataPaths.Default);
        }
    }

    private static int Alive(JungleScheduler scheduler, int camp) => scheduler.MembersForCamp(camp).Count(member => member.Entity.Alive);

    private static bool Has(Entity hero, string buff) =>
        hero.Buffs.Any(state => string.Equals(state.Name, buff, StringComparison.OrdinalIgnoreCase));
}

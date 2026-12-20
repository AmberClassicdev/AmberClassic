using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;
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
        // Its four spells (Data*Spell1-4) and the record numbers its scripts read (BBGetSpellEffect DataField).
        TestAssert.Equal("TT_SpiderbossVortex,TT_SpiderbossAttack3,TT_SpiderbossAttack2,TT_SpiderbossAttack",
            string.Join(",", Enumerable.Range(1, 4).Select(slot => boss.Raw[InibinReader.KeyHash($"Data*Spell{slot}")].ToString())), "Vilemaw's spell slots");
        var vortex = data.Spell("TT_SpiderbossVortex").Raw;
        TestAssert.Near(1.4, vortex[InibinReader.KeyHash("SpellData*ChannelDuration")].AsDouble(), 1e-6, "the Vortex's ChannelDuration");
        TestAssert.Near(1500.0, vortex[InibinReader.KeyHash("SpellData*CastRange")].AsDouble(), 1e-6, "the Vortex's CastRange");
        TestAssert.Near(45.0, vortex[InibinReader.KeyHash("SpellData*CastConeAngle")].AsDouble(), 1e-6, "the Vortex's CastConeAngle");
        var root = GameDataPaths.AuthoredRoot;
        TestAssert.True(root is not null, "the authored scripts root is located");
        foreach (var name in new[]
                 {
                     "Spells/TreelineMasterBuff.lua", "Spells/TreelineMasterBuffT1Left.lua", "Spells/TreelineMasterBuffT1Right.lua",
                     "Spells/TreelineMasterBuffT2.lua", "Spells/TT_BossBuff.lua", "Spells/TT_SpiderbossAttackDebuff.lua",
                     "Spells/TT_SpiderbossApplicator.lua", "Spells/TT_SpeedShrine_Aura.lua", "Spells/TT_SpeedShrine_Buff.lua",
                     "Spells/TT_ActionTimer.lua", "Spells/TT_ActionTimer2.lua", "Spells/TT_SpiderbossAttack.lua", "Spells/TT_SpiderbossAttack2.lua",
                     "Spells/TT_SpiderbossAttack3.lua", "Spells/TT_SpiderbossVortex.lua", "Spells/TT_SpiderbossVortexStun.lua",
                     "Spells/TT_SpiderbossSmashSequence.lua", "Spells/TT_SpiderbossSmashCaster.lua", "Spells/TT_SpiderbossStingTimer.lua",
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
            // What the clients are shown (TwistedTreelineScript.Presentation): the meter at rest at two thirds of the altar's 60000 mana, the
            // neutral chains, the lock buff and the locked idle; a client's first sight binds the meter and names the minimap icon, once.
            TestAssert.Near(60000.0, west.Unit!.MaxMana, 1e-6, "the altar's mana pool is its record's 60000");
            TestAssert.Near(40000.0, west.Unit.Mana, 1e-6, "the meter rests at two thirds");
            TestAssert.True(west.LockFx != 0 && east.LockFx != 0, "both altars carry their neutral chains");
            TestAssert.True(Has(west.Unit, "TreelineLanternLock"), "the altar carries TreelineLanternLock until the unlock");
            TestAssert.True(Has(west.Unit, "TreelineLanternPostLockNeutral"), "and TreelineLanternPostLockNeutral, as in Riot's replays");
            TestAssert.Equal("LockLoop1", west.Unit.ScriptAnimationOverrides["Idle1"], "the locked idle");
            var owed = script.FirstSightState(order.NetId, new HashSet<uint> { west.Unit.NetId });
            TestAssert.Equal(3, owed.Count, "first sight of a neutral altar: the meter's binding, the altar's facing and the icon");
            TestAssert.True(owed[0].Plaintext.Span[0] == 0xDC && owed[0].Plaintext.Span[11] == 2 && owed[0].Plaintext.Span[10] == 0,
                "0xDC binds flex 0 to the altar's own resource, smoothed (mode 2, index 0, as Riot's replays)");
            TestAssert.True(owed[1].Plaintext.Span[0] == 0x54, "the altar's FaceDirection");
            TestAssert.True(owed[2].Plaintext.Span[0] == 0xE2 &&
                System.Text.Encoding.ASCII.GetString(owed[2].Plaintext.Span[9..21]) == "AltarInitial", "the minimap icon before the unlock");
            TestAssert.Equal(0, script.FirstSightState(order.NetId, new HashSet<uint> { west.Unit.NetId }).Count, "told once");

            // Locked until 2:00.
            // Owner decision, 19 December 2026: the whole platform counts (430 from the middle). Order stands at its edge, Chaos just off the
            // East one.
            order.Position = new Position2(TwistedTreelineScript.WestAltar.X + 420.0, TwistedTreelineScript.WestAltar.Z);
            chaos.Position = new Position2(TwistedTreelineScript.EastAltar.X + 440.0, TwistedTreelineScript.EastAltar.Z);
            Run(119.0);
            TestAssert.Equal(Team.Neutral, west.Owner, "no capture before 2:00");
            TestAssert.Near(0.0, west.Progress, 1e-9, "no progress before 2:00");
            Run(124.0);
            TestAssert.True(west.Unlocked && west.LockFx == 0 && west.UnlockFx != 0, "the unlock ends the chains and plays the unlock effect");
            TestAssert.True(west.Progress > 0.0, "a champion 420 from the middle is on the altar");
            TestAssert.Near(0.0, east.Progress, 1e-9, "a champion 440 from the middle is not");
            chaos.Position = chaosHome;
            TestAssert.False(Has(west.Unit, "TreelineLanternLock"), "the lock buff ends at the unlock");
            TestAssert.Equal(0, west.Unit.ScriptAnimationOverrides.Count, "the locked idle ends when the altar opens");
            TestAssert.True(west.Beams.ContainsKey(order.NetId) && west.CaptureSoundFx != 0, "the capturing champion carries the beam and the altar sounds");
            TestAssert.True(west.Lantern == 5 && west.LanternFx != 0, $"the neutral lantern (5) from the opening, unmoved by a capture of the neutral altar ({west.Lantern})");
            TestAssert.True(Has(order, "TreelineLanternCap"), "the capturing champion holds TreelineLanternCap");
            TestAssert.Near(40000.0 + 20000.0 * west.Progress, west.Unit.Mana, 1e-6, "an Order capture fills the meter toward 60000");

            // ~8 s alone on it.
            Run(127.0);
            TestAssert.Equal(Team.Neutral, west.Owner, "7 s is not enough");
            var goldBefore = order.Gold;
            Run(128.5);
            TestAssert.Equal(Team.Order, west.Owner, "Order takes the West altar in 8 s");
            TestAssert.True(west.LockedUntil > 217.0 && west.LockedUntil < 219.0, $"sealed 90 s ({west.LockedUntil})");
            TestAssert.True(west.Unit.Team == Team.Order && west.Locked, "the altar turns to its captor's team and is locked");
            TestAssert.True(west.Beams.Count == 0 && west.CaptureSoundFx == 0 && west.UnlockFx == 0, "the capture's effects end");
            TestAssert.True(west.Lantern == 9 && west.LanternFx != 0, $"the lantern shows Order's 9 ({west.Lantern})");
            TestAssert.False(Has(order, "TreelineLanternCap"), "TreelineLanternCap ends with the capture");
            TestAssert.True(Has(west.Unit, "TreelineLanternPostLockOrder") && Has(west.Unit, "TreelineLanternPostLockNeutral"),
                "the altar holds TreelineLanternPostLockOrder beside the neutral one");
            TestAssert.True(order.Gold - goldBefore >= 80.0 - 1e-6 && order.Gold - goldBefore < 85.0, $"the capturer earns 80 gold ({order.Gold - goldBefore:0.0})");
            TestAssert.Near(40000.0, west.Unit.Mana, 1e-6, "the meter is back at rest");
            TestAssert.True(Has(west.Unit, "TreelineLanternLock"), "the lock buff is back for the 90 s");
            TestAssert.Equal(0u, west.LockFx, "the chains come 3.1 s after the capture");
            Run(132.0);
            TestAssert.True(west.LockFx != 0 && west.LockFlashFx != 0, "the owner's chains and flash");
            var held = script.FirstSightState(chaos.NetId, new HashSet<uint> { west.Unit.NetId });
            TestAssert.True(held.Count == 4 && held[2].Plaintext.Span[0] == 0xE1 &&
                System.Text.Encoding.ASCII.GetString(held[3].Plaintext.Span[9..20]) == "AltarLocked", "a late client gets the altar's team and locked icon");
            Run(129.0);
            TestAssert.True(Has(order, "TreelineMasterBuffT1Left") && !Has(order, "TreelineMasterBuffT0"), "Order is at tier 1 (left)");
            TestAssert.True(Has(chaos, "TreelineMasterBuffT0"), "Chaos stays at tier 0");

            // Sealed: Chaos cannot take it back for 90 s.
            order.Position = orderHome;
            chaos.Position = TwistedTreelineScript.WestAltar;
            Run(210.0);
            TestAssert.Equal(Team.Order, west.Owner, "sealed altar");
            TestAssert.Near(40000.0, west.Unit.Mana, 1e-6, "a sealed altar's meter does not move");
            TestAssert.Near(0.0, west.Progress, 1e-9, "no progress while sealed");
            Run(west.LockedUntil + 1.0);
            TestAssert.Equal(8, west.Lantern, "Chaos capturing Order's altar: the lantern steps once toward Chaos");
            Run(west.LockedUntil + 4.0);
            TestAssert.Equal(7, west.Lantern, "and once more past a third of the capture");
            Run(west.LockedUntil + 8.5);
            TestAssert.Equal(Team.Chaos, west.Owner, "Chaos takes it once unsealed");
            TestAssert.Equal(1, west.Lantern, "the lantern shows Chaos's 1");
            TestAssert.True(Has(west.Unit, "TreelineLanternPostLockChaos") && !Has(west.Unit, "TreelineLanternPostLockOrder"),
                "the Chaos post-lock buff replaces Order's");
            TestAssert.True(west.Unit.Team == Team.Chaos && west.OwnedFx == 0, "the altar turns to Chaos and the last owner's ring ends");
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

    /// <summary>
    /// The 1.0.0.150 client's ids and params for the map's two announcements (CombatPackets.OnCaptureAltar, OnKillSpiderBoss): 150 event
    /// 122 OnCaptureAltar with ParamsCapturePoint (source, other, point: 0 LeftAltar, 1 RightAltar) in 18 bytes, 150 event 120
    /// OnKillSpiderBoss with ParamsMinionKill (source, other, two u32) in 22 bytes, both as 0x43 on the 150 wire.
    /// </summary>
    [Check("map10.announcement-packets")]
    public static void AnnouncementPacketsAreThe150Events()
    {
        const uint hero = 0x40000001, altar = 0x40000101, boss = 0x40000201;
        var units = new Patch150Units();
        foreach (var index in new[] { 0, 1 })
        {
            var capture = CombatPackets.OnCaptureAltar(hero, altar, index);
            TestAssert.Equal(18, capture.Plaintext.Length, "0x4B, 0, event, source and ParamsCapturePoint's 8 bytes");
            var wire = Patch150Wire.ToClient(LeagueProtocolConstants.CombatChannel, capture.Plaintext.ToArray(), units)!;
            TestAssert.Equal(18, wire.Length);
            TestAssert.Equal((byte)0x43, wire[0], "OnEventWorld on the 150 wire");
            TestAssert.Equal((byte)122, wire[5], "150 OnCaptureAltar");
            TestAssert.Equal(hero, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(6)), "the capturer is the source");
            TestAssert.Equal(altar, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(0xA)), "the altar is the other unit");
            TestAssert.Equal(index, BinaryPrimitives.ReadInt32LittleEndian(wire.AsSpan(0xE)), "the altar token: 0 LeftAltar, 1 RightAltar");
        }
        var kill = CombatPackets.OnKillSpiderBoss(hero, boss);
        TestAssert.Equal(22, kill.Plaintext.Length, "0x4B, 0, event, source and ParamsMinionKill's 12 bytes");
        var killWire = Patch150Wire.ToClient(LeagueProtocolConstants.CombatChannel, kill.Plaintext.ToArray(), units)!;
        TestAssert.Equal((byte)0x43, killWire[0]);
        TestAssert.Equal((byte)120, killWire[5], "150 OnKillSpiderBoss");
        TestAssert.Equal(hero, BinaryPrimitives.ReadUInt32LittleEndian(killWire.AsSpan(6)), "the killer is the source");
        TestAssert.Equal(boss, BinaryPrimitives.ReadUInt32LittleEndian(killWire.AsSpan(0xA)), "Vilemaw is the other unit");
        TestAssert.Equal(0UL, BinaryPrimitives.ReadUInt64LittleEndian(killWire.AsSpan(0xE)), "the two unread u32");
        // The rest of the 150 tail: server 110 + n is 150 112 + n (OnReplayFastForwardStart to OnCaptureAltar_Spectator).
        for (var n = 0; n < 12; n++)
        {
            var world = CombatPackets.OnEventWorld((byte)(110 + n), hero).Plaintext.ToArray();
            TestAssert.Equal((byte)(112 + n), Patch150Wire.ToClient(LeagueProtocolConstants.CombatChannel, world, units)![5], $"server event {110 + n}");
        }

        // Only Vilemaw's death, and only with a champion credited.
        var champion = new Entity(hero, EntityKind.Hero, UnitType.Hero, Team.Chaos, new Position2(0.0, 0.0));
        var vilemaw = new Entity(boss, EntityKind.Neutral, UnitType.Monster, Team.Neutral, new Position2(7711.0, 10080.0)) { Name = "TT_Spiderboss" };
        var golem = new Entity(boss + 1, EntityKind.Neutral, UnitType.Monster, Team.Neutral, new Position2(0.0, 0.0)) { Name = "TT_NGolem" };
        var minion = new Entity(boss + 2, EntityKind.Minion, UnitType.Minion, Team.Order, new Position2(0.0, 0.0));
        TestAssert.True(TreelineAnnouncements.UnitDied(vilemaw, champion)?.Plaintext.ToArray().SequenceEqual(kill.Plaintext.ToArray()) == true,
            "Vilemaw slain by a champion");
        TestAssert.True(TreelineAnnouncements.UnitDied(golem, champion) is null, "another monster");
        TestAssert.True(TreelineAnnouncements.UnitDied(vilemaw, null) is null, "no killer credited");
        TestAssert.True(TreelineAnnouncements.UnitDied(vilemaw, minion) is null, "no champion credited");
    }

    /// <summary>
    /// In a map 10 match an altar capture reaches both clients as OnCaptureAltar from the capturing champion, and Vilemaw's death as
    /// OnKillSpiderBoss from the champion credited with it.
    /// </summary>
    [Check("map10.altar-and-vilemaw-announcements", Serial = true, TimeoutSeconds = 300)] // Serial: the match reads the process's map.
    public static void AltarAndVilemawAnnouncementsReachBothTeams()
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
            var script = (runtime.Dependencies.Simulation as ProductionSimulationDriver)?.MapScript?.Target as TwistedTreelineScript;
            TestAssert.True(script is not null, "map 10 runs TwistedTreelineScript");
            var captures = runtime.Session.Participants.ToDictionary(participant => participant.Team, _ => new Capture());
            foreach (var participant in runtime.Session.Participants)
                runtime.Delivery.AddObserver(new ReplicationObserver(1000 + participant.PlayerId, participant.Team, participant.Hero!.NetId,
                    captures[participant.Team], ready: true, view: participant.View));
            var order = runtime.Session.Participants.Single(participant => participant.Team == Team.Order).Hero!;
            var chaos = runtime.Session.Participants.Single(participant => participant.Team == Team.Chaos).Hero!;
            var units = new Patch150Units();
            List<byte[]> Announcements(Team team)
            {
                runtime.Delivery.Flush();
                var found = captures[team].Packets.Select(packet => packet.Plaintext.ToArray()).Where(bytes => bytes[0] == 0x4B &&
                    bytes[5] is CombatPackets.CaptureAltar or CombatPackets.KillSpiderBoss).ToList();
                captures[team].Packets.Clear();
                return found;
            }

            order.Position = TwistedTreelineScript.EastAltar;
            for (var now = 1.0; now <= 130.0; now = Math.Round(now + 0.25, 6)) script!.Tick(now);
            TestAssert.Equal(Team.Order, script!.Altars[1].Owner, "Order takes the East altar");
            foreach (var team in new[] { Team.Order, Team.Chaos })
            {
                var sent = Announcements(team);
                TestAssert.Equal(1, sent.Count, $"{team}'s client gets one OnCaptureAltar");
                var wire = Patch150Wire.ToClient(LeagueProtocolConstants.CombatChannel, sent[0], units)!;
                TestAssert.Equal((byte)122, wire[5], "150 OnCaptureAltar");
                TestAssert.Equal(order.NetId, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(6)), "from the capturer");
                TestAssert.Equal(script.Altars[1].Unit!.NetId, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(0xA)), "the altar");
                TestAssert.Equal(1, BinaryPrimitives.ReadInt32LittleEndian(wire.AsSpan(0xE)), "RightAltar (East)");
            }

            var vilemaw = runtime.World.Register(new Entity(runtime.World.Allocate(UnitType.Monster), EntityKind.Neutral, UnitType.Monster,
                Team.Neutral, new Position2(7711.0, 10080.0)) { Name = "TT_Spiderboss", Health = 1.0, MaxHealth = 3200.0 });
            TestAssert.True(runtime.Combat.Kill(vilemaw, chaos.NetId), "Vilemaw dies");
            foreach (var team in new[] { Team.Order, Team.Chaos })
            {
                var sent = Announcements(team);
                TestAssert.Equal(1, sent.Count, $"{team}'s client gets one OnKillSpiderBoss");
                var wire = Patch150Wire.ToClient(LeagueProtocolConstants.CombatChannel, sent[0], units)!;
                TestAssert.Equal(22, wire.Length);
                TestAssert.Equal((byte)120, wire[5], "150 OnKillSpiderBoss");
                TestAssert.Equal(chaos.NetId, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(6)), "from the killer");
                TestAssert.Equal(vilemaw.NetId, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(0xA)), "Vilemaw");
            }
        }
        finally
        {
            GameData.ConfigureDefault(GameDataPaths.Default);
        }
    }

    private sealed class Capture : IReplicationTransport
    {
        public List<PlaintextPacket> Packets { get; } = [];
        public void Send(PlaintextPacket packet) => Packets.Add(packet);
    }

    private static int Alive(JungleScheduler scheduler, int camp) => scheduler.MembersForCamp(camp).Count(member => member.Entity.Alive);

    private static bool Has(Entity hero, string buff) =>
        hero.Buffs.Any(state => string.Equals(state.Name, buff, StringComparison.OrdinalIgnoreCase));
}

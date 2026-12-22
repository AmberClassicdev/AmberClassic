using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation.Ai;
using Amberline.Simulation.Minions;

namespace Amberline.Tests.Core;

/// <summary>
/// 1.0.0.150 ARAM: the Proving Grounds' ARAM (AIR's map 7) is LEVELS/Map3 in the mode ARAM, played with the map's own data. Its level
/// script asks GetGameMode() and takes its ARAM branch: CreateLevelProps' ARAM turrets (ARAM{Order,Chaos}Turret{Front,Inhib,Nexus,Shrine}),
/// three melee and three caster minions a wave from 60 s, NeutralMinionSpawn's four OdinShieldRelic camps (the health relics) from 220 s,
/// and the ApplyAramBuff timer one second in. The rules are Map3's files: Constants.var (ai_StartingGold 1375, ambient experience),
/// bounty.inibin's [ARAM] section, Items.inibin's unpurchasable list.
/// </summary>
public static class Map3AramChecks
{
    [Check("map3.aram-reads-the-150-data", Serial = true)]
    public static void AramReadsTheMapsOwnData()
    {
        var previous = GameData.Default.Paths;
        GameMaps.AramMatch = true;
        var paths = GameDataPaths.Default.ForMap(GameMaps.Tutorial);
        GameData.ConfigureDefault(paths);
        try
        {
            TestAssert.Equal("ARAM", GameMaps.ScriptModeOf(GameMaps.Tutorial), "Map3's scripts run in ARAM");
            var rows = MapScriptData.TurretsFor(paths);
            TestAssert.Equal(10, rows.Count, "CreateLevelProps creates ten turrets in ARAM (four a lane side and a shrine each)");
            var expected = new Dictionary<string, (string Character, int Tower)>
            {
                ["Turret_T1_C_08"] = ("ARAMOrderTurretFront", 4), ["Turret_T1_C_07"] = ("ARAMOrderTurretInhib", 3),
                ["Turret_T1_C_09"] = ("ARAMOrderTurretNexus", 2), ["Turret_T1_C_010"] = ("ARAMOrderTurretNexus", 1),
                ["Turret_T2_L_01"] = ("ARAMChaosTurretFront", 4), ["Turret_T2_L_02"] = ("ARAMChaosTurretInhib", 3),
                ["Turret_T2_L_03"] = ("ARAMChaosTurretNexus", 2), ["Turret_T2_L_04"] = ("ARAMChaosTurretNexus", 1),
                ["Turret_OrderTurretShrine"] = ("ARAMOrderTurretShrine", 0), ["Turret_ChaosTurretShrine"] = ("ARAMChaosTurretShrine", 0),
            };
            foreach (var row in rows)
            {
                TestAssert.True(expected.TryGetValue(row.Name, out var want), $"{row.Name} is one of Map3's ARAM turrets");
                TestAssert.Equal(want.Character, row.Character, $"{row.Name}'s character");
                TestAssert.Equal(want.Tower, row.TowerId, $"{row.Name}'s tower id");
            }
            TestAssert.Equal(TurretTier.Outer, MapDefinitions.TurretTiers["Turret_T1_C_08"], "the front tower is the outer tier");
            TestAssert.Equal(TurretTier.Fountain, MapDefinitions.TurretTiers["Turret_ChaosTurretShrine"], "the shrines are fountain turrets");
            var camps = MapScriptData.NeutralCampsFor(paths);
            TestAssert.Equal(4, camps.Count, "NeutralMinionSpawn builds Map3's four relic camps in ARAM");
            TestAssert.Equal(1375.0, GameData.Default.LevelConstants.Values["ai_StartingGold"], "Map3's starting gold");
            var items = MapItemRules.Load(paths);
            TestAssert.False(items.UseExplicitItemInclusion, "ARAM's shop is not the tutorial's explicit list");
            foreach (var item in new[] { 2044, 2043, 3026, 3041, 3154 })
                TestAssert.False(items.AllowsPurchase(item), $"item {item} is on Map3's unpurchasable list");
            TestAssert.True(items.AllowsPurchase(3089), "Rabadon's Deathcap is sold");
            TestAssert.Equal(2007, GameData.Default.ExtraSummonerItemId, "Map3's extra summoner item outside the tutorial is 2007 (TeleportHomeDisabled)");
            TestAssert.False(new ItemCatalog(paths).Get(2007)?.SpellName is { Length: > 0 }, "item 2007 names no spell: no Recall in ARAM");
        }
        finally
        {
            GameMaps.AramMatch = false;
            GameData.ConfigureDefault(previous);
        }
    }

    /// <summary>
    /// The minions of ARAM grow with the match: Map3's UpgradeMinionTimer, every 150 s outside the tutorial, raises entry 1 of the script's
    /// bonus lists, the one GetMinionSpawnInfo reads for its single lane. Riot's ARAM game (1.0.0.151 replay 8ee38b94) paid 26, 26.5, 27,
    /// 27.5 gold for the melee minions of its successive 150 s and 19, 19.5, 20, 20.5 for the casters.
    /// </summary>
    [Check("map3.aram-minions-grow-every-150-seconds", Serial = true)]
    public static void AramMinionsGrowEvery150Seconds()
    {
        var previous = GameData.Default.Paths;
        GameMaps.AramMatch = true;
        var paths = GameDataPaths.Default.ForMap(GameMaps.Tutorial);
        GameData.ConfigureDefault(paths);
        try
        {
            var level = new Amberline.Simulation.Ai.LevelScriptHost(new WorldState(), new Amberline.Simulation.Ai.AiScriptCatalog(paths));
            level.OnLevelInit(0.0);
            foreach (var (time, upgrades) in new[] { (149.0, 0), (151.0, 1), (301.0, 2), (751.0, 5) })
            {
                level.AdvanceTo(time);
                foreach (var team in new[] { Team.Order, Team.Chaos })
                {
                    var melee = level.EconomyOf(team, "C").StatsOf(MinionType.Melee, team);
                    var caster = level.EconomyOf(team, "C").StatsOf(MinionType.Caster, team);
                    TestAssert.Near(26.0 + 0.5 * upgrades, melee.GoldReward, 1e-9, $"{team} melee gold at {time} s");
                    TestAssert.Near(19.0 + 0.5 * upgrades, caster.GoldReward, 1e-9, $"{team} caster gold at {time} s");
                    TestAssert.Near(MinionDefinitions.BaseStats(MinionType.Melee, team).MaxHealth + 20.0 * upgrades, melee.MaxHealth, 1e-6,
                        $"{team} melee health at {time} s (MELEE_HEALTH_UPGRADE 20)");
                }
            }
        }
        finally
        {
            GameMaps.AramMatch = false;
            GameData.ConfigureDefault(previous);
        }
    }

    [Check("map3.aram-match-plays-the-scripts-aram", Serial = true, TimeoutSeconds = 900)]
    public static void AramMatchPlaysTheScriptsAram()
    {
        var root = Path.Combine(Path.GetTempPath(), "league-map3-aram-" + Guid.NewGuid().ToString("N"));
        var buffed = false;
        var waveMinions = 0;
        var relics = 0;
        string[] turretCharacters = [];
        string? mode = null;
        try
        {
            var report = Amberline.Tools.Diagnostics.HeadlessMatch.Run(new Amberline.Tools.Diagnostics.HeadlessMatchOptions(150, Path.Combine(root, "aram"), 4.0)
            {
                MapId = GameMaps.Tutorial,
                GameMode = GameMaps.AramMode,
                OnStep = runtime =>
                {
                    var now = runtime.World.Clock.Now();
                    mode ??= GameMaps.ScriptModeOf(GameMaps.Tutorial);
                    if (turretCharacters.Length == 0)
                        turretCharacters = runtime.World.Entities.Values.Where(unit => unit.Kind == EntityKind.Turret)
                            .Select(unit => MapDefinitions.TurretCharacterOf(unit.Name, MapDefinitions.TurretTiers[unit.Name], unit.Team)).ToArray();
                    if (now > 3.0 && !buffed)
                        buffed = runtime.World.Heroes().All(hero => hero.Buffs.Any(buff => buff.Name == "ARAMPassiveBonuses") &&
                                                                     hero.Buffs.Any(buff => buff.Name == "ARAMShopDisable"));
                    waveMinions = Math.Max(waveMinions, runtime.World.Entities.Values.Count(unit => unit.Alive && unit.Kind == EntityKind.Minion));
                    relics = Math.Max(relics, runtime.World.Entities.Values.Count(unit => unit.Alive && unit.Kind is EntityKind.Monster or EntityKind.Neutral));
                },
            });
            Console.WriteLine(report.Summary());
            TestAssert.True(report.Outcome is "cap" or "natural", $"the match runs ({report.Outcome})");
            TestAssert.Equal("ARAM", mode, "the match's scripts run in ARAM");
            TestAssert.Equal(10, turretCharacters.Length, "the ten ARAM turrets stand");
            TestAssert.True(turretCharacters.All(character => character.StartsWith("ARAM", StringComparison.Ordinal)),
                $"every turret is an ARAM character ({string.Join(", ", turretCharacters)})");
            TestAssert.True(buffed, "ApplyAramBuff gives every champion the Proving Grounds Aura and the shop lock");
            TestAssert.True(waveMinions >= 6, $"the lane waves walk from 60 s ({waveMinions} minions at most)");
            TestAssert.True(relics >= 4, $"the four health relics stand from 220 s (the engine's 100 s and the script's GroupDelaySpawnTime 120) ({relics})");
        }
        finally
        {
            GameMaps.AramMatch = false;
            try { Directory.Delete(root, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>
    /// The game server's own start order (Amberline.Server Program.Main, then BuiltinServerMatchFactory.Create): the process default is
    /// set for Map3, the game data and the navigation grid are loaded, and only then does the match composition learn the mode. Whatever
    /// read Map3 before that read the Basic Tutorial; the ARAM match must still stand on ARAM's structures (the project owner's game of 19 December:
    /// the server ran the tutorial's four turrets, 1800 HP nexuses and 1500 HP dampeners under a client in ARAM).
    /// </summary>
    [Check("map3.aram-after-the-servers-start-order", Serial = true)]
    public static void AramMatchStandsOnAramStructuresAfterTheServersStartOrder()
    {
        var previous = GameData.Default.Paths;
        TestAssert.False(GameMaps.AramMatch, "the server process starts with no mode set");
        var paths = GameDataPaths.Default.ForMap(GameMaps.Tutorial);
        GameData.ConfigureDefault(paths);
        try
        {
            var data = new GameData(paths);
            var navigation = NavigationGrid.Load(paths);
            var runtime = Amberline.Network.Sessions.MatchRuntime.CreateProduction(navigation, data, mapId: GameMaps.Tutorial, gameMode: GameMaps.AramMode);
            runtime.Session.CreateWorld();
            TestAssert.True(GameMaps.AramMatch, "the composition sets the ARAM match");
            var turrets = runtime.World.Entities.Values.Where(unit => unit.Kind == EntityKind.Turret).ToArray();
            TestAssert.Equal(10, turrets.Length, $"the ten ARAM turrets stand ({string.Join(", ", turrets.Select(turret => turret.Name))})");
            foreach (var turret in turrets)
                TestAssert.True(MapDefinitions.TurretCharacterOf(turret.Name, MapDefinitions.TurretTiers[turret.Name], turret.Team).StartsWith("ARAM", StringComparison.Ordinal),
                    $"{turret.Name} is an ARAM character");
            var nexuses = runtime.World.Entities.Values.Where(unit => unit.Kind == EntityKind.Nexus).ToArray();
            TestAssert.Equal(2, nexuses.Length, "two nexuses");
            foreach (var nexus in nexuses)
                TestAssert.Equal(5500.0, nexus.MaxHealth, $"{nexus.Name} has ObjectCFG's mMaxHP, not mMaxHPTutorial (1800)");
            var inhibitors = runtime.World.Entities.Values.Where(unit => unit.Kind == EntityKind.Inhibitor).ToArray();
            TestAssert.Equal(2, inhibitors.Length, "two dampeners");
            foreach (var inhibitor in inhibitors)
                TestAssert.Equal(4000.0, inhibitor.MaxHealth, $"{inhibitor.Name} has Constants.var's bar_MaxHP, not bar_MaxHPTutorial (1500)");
        }
        finally
        {
            GameMaps.AramMatch = false;
            GameData.ConfigureDefault(previous);
        }
    }
}

using Amberline.Core;
using Amberline.Data;

namespace Amberline.Tests;

/// <summary>
/// Batch 563 (Basic Tutorial, phase 1): map 3 sets up from its shipped scene (<see cref="MapLayout.FromScene"/>). 1.0.0.150 copy of
/// host/'s check (fixed on the 1.0.0.132 Map3): the 150 LEVELS/Map3 is the Proving Grounds that ARAM is played on, a new scene. The numbers
/// are that scene's (Scene/*.SCB central points), CreateLevelProps.luaobj's CreateLevelPropsTutorial (the three tutorial rows, towers 3, 4
/// and 3), Scene/CFG/ObjectCFG.cfg (HQ mMaxHPTutorial 1800, mBaseStaticHPRegen 20) and Constants.var bar_MaxHPTutorial (1500).
/// </summary>
public static class Map3LayoutChecks
{
    [Check("map3.layout-matches-scene")]
    public static void TheTutorialLayoutIsItsShippedScene()
    {
        var map3 = GameDataPaths.Default.ForMap(GameMaps.Tutorial);
        TestAssert.Equal("Map3", map3.MapName, "map 3 reads LEVELS/Map3");
        TestAssert.Equal("TUTORIAL", GameMaps.ModeOf(GameMaps.Tutorial), "AIR GameMode.TUTORIAL");
        TestAssert.False(GameMaps.AramMatch, "the check builds the Basic Tutorial, not an ARAM game");
        var layout = MapLayout.For(map3);

        // CreateLevelPropsTutorial's three CreateChildTurret rows: Order T1_C_07 (tower 3) and T1_C_08 (4), Chaos T2_L_01 (3).
        var turrets = new (string Name, Team Team, double X, double Z)[]
        {
            ("Turret_T1_C_07", Team.Order, 3836.6479, 3834.5010),
            ("Turret_T1_C_08", Team.Order, 4980.4883, 4967.6826),
            ("Turret_T2_L_01", Team.Chaos, 7818.3623, 7665.6816),
        };
        TestAssert.Equal(turrets.Length, layout.Turrets.Count, "the tutorial creates three turrets");
        for (var index = 0; index < turrets.Length; index++)
        {
            var (name, team, x, z) = turrets[index];
            TestAssert.Equal(name, layout.Turrets[index].Name, $"turret {index}");
            TestAssert.Equal(team, layout.Turrets[index].Team, name + " team");
            Near(x, z, layout.Turrets[index].Position, name);
        }
        TestAssert.Equal("OrderTurretTutorial", layout.TurretRows.Single(row => row.Name == "Turret_T1_C_08").Character, "the Order rows' character");
        TestAssert.Equal("ChaosTurretTutorial", layout.TurretRows.Single(row => row.Name == "Turret_T2_L_01").Character, "the Chaos row's character");

        // HQs mMaxHPTutorial 1800 (mMaxHP 5500 is ARAM's) with mBaseStaticHPRegen 20, barracks bar_MaxHPTutorial 1500 (bar_MaxHP 4000).
        Near(1891.8784, 1965.3950, layout.Nexuses[0].Position, "HQ_T1");
        Near(11002.7646, 10625.4668, layout.Nexuses[1].Position, "HQ_T2");
        foreach (var nexus in layout.Nexuses)
        {
            TestAssert.Near(1800.0, nexus.MaxHealth, 1e-9, nexus.Name + " ObjectCFG mMaxHPTutorial");
            TestAssert.Near(20.0, nexus.HealthRegen, 1e-9, nexus.Name + " mBaseStaticHPRegen");
        }
        TestAssert.Equal("Barracks_T1_C1,Barracks_T2_C1", string.Join(",", layout.Inhibitors.Select(inhibitor => inhibitor.Name)), "two centre barracks");
        Near(3130.9624, 3191.5684, layout.Inhibitors[0].Position, "Barracks_T1_C1");
        Near(9679.9346, 9435.8691, layout.Inhibitors[1].Position, "Barracks_T2_C1");
        foreach (var inhibitor in layout.Inhibitors) TestAssert.Near(1500.0, inhibitor.MaxHealth, 1e-9, inhibitor.Name + " bar_MaxHPTutorial");

        // One centre lane: the two barracks markers and fifteen __NAV markers.
        TestAssert.Equal("C", string.Join(",", layout.Lanes), "Map3 ships Barracks_T{1,2}_C1 only");
        var spine = layout.LanePaths["C"];
        TestAssert.Equal(17, spine.Count, "the two barracks markers and fifteen __NAV markers");
        Near(1976.6465, 2371.5344, spine[0], "____P_Order_Spawn_Barracks__C01");
        Near(2214.9148, 2754.2092, spine[1], "__NAV_C02");
        Near(10188.5273, 10319.7109, spine[15], "__NAV_C016");
        Near(10597.6953, 10548.8789, spine[16], "____P_Chaos_Spawn_Barracks__C01");

        Near(889.7014, 1111.2827, layout.TeamSpawn(Team.Order), "__Spawn_T1");
        Near(11995.6279, 11450.8105, layout.TeamSpawn(Team.Chaos), "__Spawn_T2");
        TestAssert.Equal("OrderShop01", layout.ShopName(Team.Order), "Map3's order shop mesh name");
        Near(556.7381, 1887.2766, layout.ShopPosition(Team.Order), "OrderShop01");
    }

    /// <summary>
    /// 1.0.0.150: the Basic Tutorial reads Map3's tutorial sections (the 150 client's strings EXPTutorial, TimeDeadPerLevelTutorial,
    /// ai_AmbientXPAmountTutorial), which hold the 1.0.0.132 tutorial's numbers; the plain sections are the ARAM game's.
    /// </summary>
    [Check("map3.tutorial-reads-the-tutorial-curve-death-times-and-ambient-experience")]
    public static void TheTutorialReadsItsOwnSections()
    {
        TestAssert.False(GameMaps.AramMatch, "the check builds the Basic Tutorial, not an ARAM game");
        var rules = Amberline.Simulation.Combat.MapProgressionRules.Load(GameDataPaths.Default.ForMap(GameMaps.Tutorial));
        TestAssert.Near(100.0, rules.ExperienceThreshold(2), 0.0, "EXPTutorial*Level2 (EXP*Level2 is ARAM's 1)");
        TestAssert.Near(6200.0, rules.ExperienceThreshold(3), 0.0, "EXPTutorial*Level3");
        TestAssert.Near(40.0, rules.BaseDeathTime(1), 0.0, "TimeDeadPerLevelTutorial*Level01 (TimeDeadPerLevel is ARAM's 8)");
        TestAssert.Near(3500000.0, rules.BaseDeathTime(5), 0.0, "TimeDeadPerLevelTutorial*Level05");
        var constants = new GameData(GameDataPaths.Default.ForMap(GameMaps.Tutorial)).LevelConstants.Values;
        TestAssert.Near(0.0, constants["ai_AmbientXPAmountTutorial"], 0.0, "the tutorial's ambient experience");
        TestAssert.Near(5.0, constants["ai_AmbientXPAmount"], 0.0, "the ARAM game's");
    }

    private static void Near(double x, double z, Position2 actual, string what)
    {
        TestAssert.Near(x, actual.X, 1e-3, what + " X");
        TestAssert.Near(z, actual.Z, 1e-3, what + " Z");
    }
}

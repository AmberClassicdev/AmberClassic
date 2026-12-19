using Amberline.Simulation.Combat;

namespace Amberline.Tests;

public static class ProgressionChecks
{
    [Check("combat.progression.death-timer-boundaries")]
    public static void DeathTimerBoundaries()
    {
        var expectedBase = new[] { 12.0, 14.0, 16.0, 19.0, 22.0, 25.0,
            28.0, 30.0, 32.0, 34.0, 36.0, 38.0, 40.0, 42.0, 44.0,
            46.0, 48.0, 50.0 };
        for (var level = 1; level <= expectedBase.Length; level++)
            TestAssert.Near(expectedBase[level - 1], ProgressionRules.BaseDeathTime(level), 1e-12,
                $"Map1 death time level {level}");

        TestAssert.Near(50.0, ProgressionRules.DeathTime(18, 1499.999), 1e-12);
        TestAssert.Near(50.0, ProgressionRules.DeathTime(18, 1500.0), 1e-12);
        TestAssert.Near(50.0, ProgressionRules.DeathTime(18, 1559.999), 1e-12);
        TestAssert.Near(50.0 * (1.0 + ProgressionRules.DeathTimeScalingIncrease),
            ProgressionRules.DeathTime(18, 1560.0), 1e-12);
        TestAssert.Near(50.0 * Math.Min(ProgressionRules.DeathTimeScalingCap,
            1.0 + 25.0 * ProgressionRules.DeathTimeScalingIncrease),
            ProgressionRules.DeathTime(18, 3000.0), 1e-12);
        TestAssert.Near(75.0, ProgressionRules.DeathTime(18, 3060.0), 1e-12);
        TestAssert.Near(75.0, ProgressionRules.DeathTime(18, 99999.0), 1e-12);
    }

    [Check("combat.progression.bounty-streaks")]
    public static void BountyStreaks()
    {
        TestAssert.Near(300.0, ProgressionRules.HeroBounty(1, 0, false), 1e-9);
        // 1.0.0.150 bounty.inibin [Global] KillStreakBonus .1042 (132: .1), MaxKillStreakBonus 2: the 600 cap of V1.0.0.138.
        TestAssert.Near(331.26, ProgressionRules.HeroBounty(2, 0, false), 1e-9);
        TestAssert.Near(700.0, ProgressionRules.HeroBounty(20, 0, true), 1e-12);
        TestAssert.Near(300.0 * ProgressionRules.MaxKillStreakBonus + 100.0,
            ProgressionRules.HeroBounty(20, 0, true), 1e-12);
        TestAssert.Near(300.0 * Math.Pow(1.0 - ProgressionRules.DeathStreakPenalty, .4),
            ProgressionRules.HeroBounty(1, 1, false), 1e-9);
        TestAssert.Near(400.0, ProgressionRules.HeroBounty(1, 0, true), 1e-9);
        TestAssert.Near(300.0 * ProgressionRules.MinDeathStreakPenalty,
            ProgressionRules.HeroBounty(1, 100, false), 1e-9);
    }

    [Check("combat.progression.assist-window")]
    public static void AssistWindow()
    {
        TestAssert.Near(15.0, CombatService.AssistCreditSeconds, 1e-12,
            "bounty.ini assist duration override");
        TestAssert.Near(.5834, ProgressionRules.GoldPoolForAssist, 1e-12,
            "bounty.ini assist gold pool");
    }

    [Check("combat.progression.shared-unit-xp")]
    public static void SharedUnitExperience()
    {
        TestAssert.Near(100.0, ProgressionRules.SharedUnitExperience(100.0, 1), 1e-12);
        // 1.0.0.150 LEVELS/Map1/Mission.inibin 0x286CC4F7..FA: 0.6, 0.4, 0.3, 0.24, the 120% pool (V1.0.0.138: 30.4% more than the 0.92 solo
        // share; 132: 0.58, 0.3867, 0.29, 0.232, 116%).
        TestAssert.Near(60.0, ProgressionRules.SharedUnitExperience(100.0, 2), 1e-12);
        TestAssert.Near(40.0, ProgressionRules.SharedUnitExperience(100.0, 3), 1e-12);
        TestAssert.Near(30.0, ProgressionRules.SharedUnitExperience(100.0, 4), 1e-12);
        TestAssert.Near(24.0, ProgressionRules.SharedUnitExperience(100.0, 5), 1e-12);
        TestAssert.Near(0.0, ProgressionRules.SharedUnitExperience(100.0, 0), 1e-12);
        // Playtest B3 #12 (26 Sept 2026): V1.0.0.104 reduces a solo lane-unit
        // kill to 92%; the shared split is unchanged by it.
        TestAssert.Near(92.0, ProgressionRules.SharedUnitExperience(100.0, 1,
            ProgressionRules.SoloLaneUnitExperience), 1e-12, "solo lane-unit XP");
        TestAssert.Near(60.0, ProgressionRules.SharedUnitExperience(100.0, 2,
            ProgressionRules.SoloLaneUnitExperience), 1e-12, "shared lane-unit XP");
    }

    [Check("combat.progression.champion-xp-rules")]
    public static void ChampionExperienceRules()
    {
        // 1.0.0.150 LEVELS/Map1/ExpCurve.inibin [ExpGrantedOnDeath]: BaseExpMultiple .55 (V1.0.0.96), LevelDifferenceExpMultiple .08 and
        // MinimumExpMultiple .15 (V1.0.0.138: more for killing higher level champions, less for lower) of the increment into the victim's
        // next level (min(level + 1, 18): a level-18 victim gives the 17-to-18 increment, 2040). A shared kill splits 110% (V1.0.0.113).
        TestAssert.Near(154.0, ProgressionRules.ChampionKillExperienceBase(1), 1e-12);
        TestAssert.Near(214.5, ProgressionRules.ChampionKillExperienceBase(2), 1e-12);
        TestAssert.Near(1122.0, ProgressionRules.ChampionKillExperienceBase(17), 1e-12);
        TestAssert.Near(1122.0, ProgressionRules.ChampionKillExperienceBase(18), 1e-12);
        TestAssert.Near(84.7,
            ProgressionRules.SharedChampionKillExperience(154.0, 2), 1e-12);
        TestAssert.Near(56.4666666666667,
            ProgressionRules.SharedChampionKillExperience(154.0, 3), 1e-12);
        TestAssert.Near(0.0,
            ProgressionRules.SharedChampionKillExperience(154.0, 0), 1e-12);
        TestAssert.Near(154.0,
            ProgressionRules.SharedChampionKillExperience(154.0, 1), 1e-12);
        // A level-7 victim (940 into level 8): 0.55 even, +0.08 a level above the recipient, floored at 0.15 five levels below and more.
        TestAssert.Near(940.0 * 0.55, ProgressionRules.ChampionKillExperience(7, 7), 1e-9);
        TestAssert.Near(1270.0 * 0.79, ProgressionRules.ChampionKillExperience(10, 7), 1e-9, "three levels above: 0.79");
        TestAssert.Near(610.0 * 0.31, ProgressionRules.ChampionKillExperience(4, 7), 1e-9, "three levels below: 0.31");
        TestAssert.Near(280.0 * 0.15, ProgressionRules.ChampionKillExperience(1, 12), 1e-9, "eleven levels below: the 0.15 floor");
    }

}

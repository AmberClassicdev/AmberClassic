using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

public static partial class BrainChecks
{
    [Check("brain.150-rework-levels-and-styles")]
    public static void ReworkLevelsAndStyles()
    {
        // Owner, 23 December 2026: a lower level errs and hesitates more; it is not held back in what it wants.
        var set = BotTuning.Load(null);
        var (hard, normal, easy) = (set["hard", "rift"], set["normal", "rift"], set["easy", "rift"]);
        foreach (var t in new[] { hard, normal, easy })
        {
            TestAssert.True(t.Rework && t.FairEyes && t.Human && t.DodgeReaction >= 0.2, $"{t.Name} sees and reacts as a person");
            TestAssert.Equal((hard.TeamEngage, hard.AllinHealthFloor, hard.FightOdds, hard.AimGiveUp), (t.TeamEngage, t.AllinHealthFloor, t.FightOdds, t.AimGiveUp), $"{t.Name} plays to win");
        }
        foreach (var (better, worse) in new[] { (hard, normal), (normal, easy) })
            TestAssert.True(better.AimError < worse.AimError && better.Hesitate < worse.Hesitate && better.Glance < worse.Glance && better.LastHitSlip < worse.LastHitSlip &&
                better.FightRead < worse.FightRead, $"{worse.Name} errs more than {better.Name}");
        foreach (var mode in new[] { "aram", "treeline", "dominion" }) TestAssert.True(!set["hard", mode].Rework, $"{mode} is as before");

        // A style is drawn from the match's draw, the same one again for the same draw, or named; it moves the numbers of its player only.
        var names = Enumerable.Range(1, 200).Select(k => new UtilityBrain(7, hard, (uint)k, ChampionClass.Fighter).Style!.Name).ToList();
        TestAssert.True(names.Distinct().Count() == BotStyle.All.Count, "every style is drawn");
        TestAssert.Equal(names[4], new UtilityBrain(9, hard, 5, ChampionClass.Fighter).Style!.Name, "by the match's draw");
        var bold = new UtilityBrain(1, hard with { Style = "aggressive" });
        TestAssert.True(bold.Tuning.AllinHealthFloor < hard.AllinHealthFloor && bold.Tuning.AimError == hard.AimError, "bolder, no better aim");
        TestAssert.True(new UtilityBrain(1, hard with { Style = "none" }).Style is null && new UtilityBrain(1, BotTuning.Hard).Style is null, "none asked for, none given");
    }
}

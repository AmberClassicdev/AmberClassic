using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

public static partial class BrainChecks
{
    [Check("brain.150-who-plays-the-fifth-generation")]
    public static void WhoPlaysTheFifthGeneration()
    {
        var set = BotTuning.Load(null);
        TestAssert.Equal(BotTuning.Hard with { FairEyes = true, DodgeReaction = 0.2, Advice = "gen-5" }, set["hard", "rift"], "the hard bots of the Rift, as measured");
        var advice = TeamAdvice.Of(set["hard", "rift"].Advice);
        TestAssert.True(ReferenceEquals(advice, TeamAdvice.Of("gen-5")) && advice.Doubt == 0.0, "the server carries what they learned");
        foreach (var mode in BotTuning.Modes)
            foreach (var name in new[] { "easy", "normal", "hard" })
            {
                if ((name, mode) == ("hard", "rift")) continue;
                var t = set[name, mode];
                TestAssert.True(t is { Gen1: true, Emboldens: true, FairEyes: false, Rework: false, TreelineHolds: false, Advice: "", Lots: 0.0, SallyLead: 7.0 }, $"{name} plays {mode} as before");
                TestAssert.Equal(set[name].DodgeReaction, t.DodgeReaction, $"and reacts as before ({name}, {mode})");
            }
    }

    [Check("brain.150-rework-styles")]
    public static void ReworkStyles()
    {
        var hard = BotTuning.Hard with { Rework = true };
        // A style is drawn from the match's draw, the same one again for the same draw, or named; it moves the numbers of its player only.
        var names = Enumerable.Range(1, 200).Select(k => new UtilityBrain(7, hard, (uint)k, ChampionClass.Fighter).Style!.Name).ToList();
        TestAssert.True(names.Distinct().Count() == BotStyle.All.Count, "every style is drawn");
        TestAssert.Equal(names[4], new UtilityBrain(9, hard, 5, ChampionClass.Fighter).Style!.Name, "by the match's draw");
        var bold = new UtilityBrain(1, hard with { Style = "aggressive" });
        TestAssert.True(bold.Tuning.AllinHealthFloor < hard.AllinHealthFloor && bold.Tuning.AimError == hard.AimError, "bolder, no better aim");
        TestAssert.True(new UtilityBrain(1, hard with { Style = "none" }).Style is null && new UtilityBrain(1, BotTuning.Hard).Style is null, "none asked for, none given");
    }
}

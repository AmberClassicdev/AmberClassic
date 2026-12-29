using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

public static partial class BrainChecks
{
    [Check("brain.150-who-plays-what-was-learned")]
    public static void WhoPlaysWhatWasLearned()
    {
        var set = BotTuning.BuiltIn();
        var numbers = typeof(BotTuning).GetProperties().Select(p => (Property: p, Within: p.GetCustomAttributes(typeof(TunableAttribute), false).Cast<TunableAttribute>().SingleOrDefault()))
            .Where(p => p.Within is not null).ToList();
        foreach (var mode in BotTuning.Modes)
            foreach (var name in new[] { "easy", "normal", "hard" })
            {
                var t = set[name, mode];
                TestAssert.Equal(name, t.Name, $"its own name ({name}, {mode})");
                if (name == "hard" && mode != "oldtreeline")
                {
                    TestAssert.True(t is { Gen1: false, Emboldens: false, FairEyes: true, DodgeReaction: 0.2, Rework: false, Lots: 0.0 }, $"a person's eyes and reaction ({mode})");
                    TestAssert.Equal(mode == "rift" ? "gen-7" : "", t.Advice, $"the advice is for the Rift's team only ({mode})");
                    foreach (var (property, within) in numbers)
                        TestAssert.True(property.GetValue(t) is double v && v >= within!.Min && v <= within.Max, $"{property.Name} within its bounds ({mode})");
                    // Only what may be learned was: a person's faults are the profile's own.
                    TestAssert.Equal((BotTuning.Hard.AimError, BotTuning.Hard.LastHitSlip, BotTuning.Hard.DodgeChance, BotTuning.Hard.Misjudge), (t.AimError, t.LastHitSlip, t.DodgeChance, t.Misjudge), $"its mistakes ({mode})");
                    continue;
                }
                TestAssert.True(t is { Gen1: true, Emboldens: true, FairEyes: false, Rework: false, TreelineHolds: false, Advice: "", Lots: 0.0, SallyLead: 7.0 }, $"{name} plays {mode} as before");
                TestAssert.Equal(set[name].DodgeReaction, t.DodgeReaction, $"and reacts as before ({name}, {mode})");
            }
        // One number of each map's own file.
        TestAssert.Equal((1.86115, 0.8163, -2.5, 2200.0), (set["hard", "rift"].GroupMiddle, set["hard", "treeline"].PressStake, set["hard", "aram"].AbyssLeave, set["hard", "dominion"].HomeGold), "each map its own numbers");
        var advice = TeamAdvice.Of(set["hard", "rift"].Advice);
        TestAssert.True(ReferenceEquals(advice, TeamAdvice.Of("gen-7")) && !ReferenceEquals(advice, TeamAdvice.Of("gen-5")) && advice.Doubt == 0.0, "the server carries what they learned");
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

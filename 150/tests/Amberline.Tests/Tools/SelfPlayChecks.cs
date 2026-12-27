using Amberline.Simulation.Bots.Brains;
using Amberline.Tools.Diagnostics;

namespace Amberline.Tests.Tools;

/// <summary>Self-play's judgement, on made-up results whose truth is known: no match is played.</summary>
public static class SelfPlayChecks
{
    /// <summary>A pair score of two noisy games around a mean, as spread as the real ones (0.5).</summary>
    private static double Noisy(Random random, double mean)
    {
        var bell = Math.Sqrt(-2.0 * Math.Log(1.0 - random.NextDouble())) * Math.Cos(2.0 * Math.PI * random.NextDouble());
        return Math.Clamp(mean + 0.5 * bell, -1.0, 1.0);
    }

    [Check("tools.selfplay-sequential-test")]
    public static void TheTestIsRarelyFooled()
    {
        double Kept(double mean, double edge = 0.2, double risk = 0.05, double? miss = null, int most = 60)
        {
            var random = new Random(4);
            var kept = 0;
            for (var run = 0; run < 1000; run++)
            {
                var pairs = new List<double>();
                var verdict = Verdict.Open;
                while (pairs.Count < most && verdict == Verdict.Open)
                {
                    pairs.Add(Noisy(random, mean));
                    verdict = SelfPlayStatistics.Judge(pairs, edge, risk, miss: miss).Verdict;
                }
                if (verdict == Verdict.Better) kept++;
            }
            return kept / 1000.0;
        }
        var (same, worse, better) = (Kept(0.0), Kept(-0.2), Kept(0.3));
        TestAssert.True(same < 0.07, $"an equal version is kept rarely ({same})");
        TestAssert.True(worse < 0.01, $"a worse one almost never ({worse})");
        TestAssert.True(better > 0.9, $"a clearly better one nearly always ({better})");
        var (trial, won) = (Kept(0.0, 0.15, 0.01, 0.1, 200), Kept(0.2, 0.15, 0.01, 0.1, 200));
        TestAssert.True(trial < 0.03, $"a trial no better than the best rarely wins its duel ({trial})");
        TestAssert.True(won > 0.85, $"one clearly better mostly does ({won})");
    }

    [Check("tools.selfplay-interval")]
    public static void TheControlIntervalHolds()
    {
        TestAssert.Near(2.262, SelfPlayStatistics.Student95(9), 0.01, "Student's t, 9 degrees of freedom");
        TestAssert.Near(2.023, SelfPlayStatistics.Student95(39), 0.005, "39 degrees of freedom");
        var random = new Random(6);
        var wrong = 0;
        for (var run = 0; run < 1000; run++)
            if (SelfPlayStatistics.Interval(Enumerable.Range(0, 40).Select(_ => Noisy(random, 0.0)).ToList()).Low > 0.0) wrong++;
        TestAssert.True(wrong < 45, $"an equal version passes the control about 25 times in 1000 ({wrong})");
    }

    [Check("tools.selfplay-search")]
    public static void TheSearchClimbsAndDoesNotInvent()
    {
        var knobs = Knob.Of(["TeamEngage", "TeamKeep", "TeamLeave", "TeamStay", "TeamJoin"]);
        var start = BotTuning.Hard;
        // The made-up truth: a best setting 0.35 of TeamEngage's range above the start and 0.3 of TeamLeave's below; the others do nothing.
        double Loss(BotTuning t) => Math.Pow(knobs[0].Share(t) - knobs[0].Share(start) - 0.35, 2) + Math.Pow(knobs[2].Share(t) - knobs[2].Share(start) + 0.3, 2);
        SelfPlaySearch.Duel Truth(double strength, int seed)
        {
            var random = new Random(seed);
            IEnumerable<double?> Play(IEnumerable<(BotTuning A, BotTuning B)> meetings)
            {
                foreach (var (a, b) in meetings) yield return Noisy(random, strength * (Loss(b) - Loss(a)));
            }
            return Play;
        }
        var closer = 0;
        for (var run = 0; run < 20; run++)
            if (Loss(SelfPlaySearch.Run(start, knobs, new SearchPlan { Seed = run }, Truth(5.0, run), _ => { }).Best) < 0.5 * Loss(start)) closer++;
        TestAssert.True(closer >= 16, $"it finds the way in most runs ({closer} of 20)");
        var moved = 0;
        for (var run = 0; run < 100; run++)
            if (SelfPlaySearch.Run(start, knobs, new SearchPlan { Seed = run }, Truth(0.0, run), _ => { }).Kept > 0) moved++;
        TestAssert.True(moved <= 30, $"settings that change nothing are mostly left alone, before any control ({moved} of 100)");
    }

    [Check("tools.selfplay-human-limits")]
    public static void HumanLimitsAreOutOfReach()
    {
        string[] human = ["ThinkEvery", "DodgeChance", "DodgeReaction", "Human", "Teamwork", "CalcError", "Misjudge", "AimError", "MoveSlop", "LastHitSlip", "FightRead", "PersonThreat", "PersonBurst"];
        var open = Knob.Of().Select(k => k.Name).Intersect(human).ToList();
        TestAssert.True(open.Count == 0, $"no human limit is a setting ({string.Join(", ", open)})");
        foreach (var name in human) TestAssert.Throws<ArgumentException>(() => Knob.Of([name]), name);
        foreach (var profile in new[] { BotTuning.Normal, BotTuning.Hard })
        {
            TestAssert.True(Knob.Sound(profile), $"{profile.Name} is sound");
            foreach (var knob in Knob.Of()) TestAssert.True(knob.Value(profile) >= knob.Min && knob.Value(profile) <= knob.Max, $"{profile.Name}'s {knob.Name} is inside its range");
        }
    }

    [Check("tools.selfplay-meetings")]
    public static void OnlySettingsMeet()
    {
        var hard = BotTuning.Hard;
        SelfPlay.Fit(hard with { FightOdds = 1.5, Advice = "x" }, hard with { FightOdds = 1.2 });
        TestAssert.Throws<ArgumentException>(() => SelfPlay.Fit(hard with { AimError = 0.0 }, hard), "a better hand is no setting");
        TestAssert.Throws<ArgumentException>(() => SelfPlay.Fit(hard with { FightOdds = 3.0 }, hard), "outside its range");
        TestAssert.Throws<ArgumentException>(() => SelfPlay.Fit(hard with { TeamKeep = 0.35 }, hard), "a team that stays in what it would not go into");
    }

    [Check("tools.selfplay-draws")]
    public static void DrawsAreFairAndTheControlIsApart()
    {
        foreach (var side in new[] { 3, 5 })
        {
            var search = Enumerable.Range(0, 300).Select(i => SelfPlayDraw.Of("search", 1, i, side)).ToList();
            var control = Enumerable.Range(0, 300).Select(i => SelfPlayDraw.Of("control", 1, i, side)).ToList();
            foreach (var draw in search.Concat(control)) TestAssert.Equal(2 * side, draw.Roster.Distinct().Count(), "nobody twice");
            TestAssert.True(!search.Select(d => d.Seed).Intersect(control.Select(d => d.Seed)).Any(), "no control seed in the search");
            TestAssert.True(!search.Select(d => string.Join(' ', d.Roster)).Intersect(control.Select(d => string.Join(' ', d.Roster))).Any(), "no control draft in the search");
        }
    }

    [Check("tools.selfplay-score")]
    public static void AWinCountsMoreThanALead()
    {
        var ahead = new SelfPlayGame(true, "cap", null, 45, 40, 5, 9, 0, 70000, 45000);
        var ugly = new SelfPlayGame(true, "natural", true, 35, 5, 20, 4, 6, 45000, 55000);
        TestAssert.True(ugly.Score > ahead.Score, $"a win from behind ({ugly.Score}) beats a lead that never ends ({ahead.Score})");
        TestAssert.True((ugly with { AWon = false }).Score < -0.5, "a loss is a loss");
    }

    [Check("tools.selfplay-reads-a-result")]
    public static void AResultIsReadFromItsOwnSide()
    {
        var file = Path.GetTempFileName();
        try
        {
            string Text(string engine, int fallen) => $$"""
                { "outcome": "natural", "winner": "Order", "duration_seconds": 900, "kills": { "Order": 3, "Chaos": 20 }, "movement_engine": "{{engine}}",
                  "towers_taken": { "Order": 1, "Chaos": 0 },
                  "structures_lost": { "Order": 2, "Chaos": 5 }, "nexus_lost": { "Order": 0, "Chaos": {{fallen}} },
                  "teams": { "Order": { "GoldEarned": 30000 }, "Chaos": { "GoldEarned": 32000 } } }
                """;
            File.WriteAllText(file, Text("client", 1));
            var (order, chaos) = (SelfPlayGame.Read(file, true), SelfPlayGame.Read(file, false));
            TestAssert.True(order is { AWon: true, KillsA: 3, KillsB: 20, StructuresA: 5, StructuresB: 2 }, $"from Order's side ({order})");
            TestAssert.True(chaos is { AWon: false, KillsA: 20, KillsB: 3, StructuresA: 2, StructuresB: 5 }, $"from Chaos's side ({chaos})");
            TestAssert.Near(0.0, order.Score + chaos.Score, 1e-9, "one side's result is the other's turned round");
            File.WriteAllText(file, Text("client", 0));
            TestAssert.Throws<InvalidOperationException>(() => SelfPlayGame.Read(file, true), "a winner whose rival's nexus stands");
            File.WriteAllText(file, Text("fallback", 1));
            TestAssert.Throws<InvalidOperationException>(() => SelfPlayGame.Read(file, true), "a game without the client's movement code");
        }
        finally { File.Delete(file); }
    }
}

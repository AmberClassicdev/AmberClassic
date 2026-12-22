using System.Globalization;
using System.Reflection;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tools.Diagnostics;

/// <summary>One setting self-play may change (<see cref="TunableAttribute"/>), read and written as a share of its range (0 to 1).</summary>
public sealed record Knob(PropertyInfo Property, double Min, double Max)
{
    public string Name => Property.Name;
    public double Value(BotTuning t) => (double)Property.GetValue(t)!;
    public double Share(BotTuning t) => (Value(t) - Min) / (Max - Min);

    /// <summary>The marked settings by name; every one of them when none is named. A setting that is not marked is refused.</summary>
    public static IReadOnlyList<Knob> Of(IReadOnlyList<string>? names = null)
    {
        var all = typeof(BotTuning).GetProperties()
            .Select(p => (Property: p, Mark: p.GetCustomAttribute<TunableAttribute>()))
            .Where(p => p.Mark is not null).Select(p => new Knob(p.Property, p.Mark!.Min, p.Mark.Max)).ToList();
        if (names is null) return all;
        return names.Select(name => all.FirstOrDefault(k => k.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) ??
            throw new ArgumentException($"'{name}' is not a setting self-play may change; those are {string.Join(", ", all.Select(k => k.Name))}")).ToList();
    }

    /// <summary>A profile with these settings moved to these shares, kept inside their ranges.</summary>
    public static BotTuning With(BotTuning t, IReadOnlyList<Knob> knobs, IReadOnlyList<double> shares)
    {
        var moved = t with { };
        for (var i = 0; i < knobs.Count; i++)
            knobs[i].Property.SetValue(moved, Math.Round(knobs[i].Min + Math.Clamp(shares[i], 0.0, 1.0) * (knobs[i].Max - knobs[i].Min), 3));
        return moved;
    }

    /// <summary>Whether the numbers make sense together: a team that would go in, stay and leave at once has no line to hold.</summary>
    public static bool Sound(BotTuning t) =>
        t.TeamEngage >= t.TeamKeep + 0.05 && t.TeamStay >= t.TeamLeave + 0.05 && t.TeamKeep >= t.TeamLeave && t.TeamEngage > t.TeamStay;
}

/// <summary>How a search spends its games.</summary>
public sealed record SearchPlan
{
    /// <summary>Pairs between two nearby versions each round, to learn which way each setting should go.</summary>
    public int Explore { get; init; } = 24;
    /// <summary>The most pairs one confirmation may take; still open then: refused.</summary>
    public int Confirm { get; init; } = 60;
    /// <summary>The least pair score worth having (0.2: 60 % of decided games against 40 %).</summary>
    public double Edge { get; init; } = 0.2;
    /// <summary>How far from the current version the two nearby ones stand, in shares of a setting's range; halved after each refusal.</summary>
    public double Reach { get; init; } = 0.2;
    public double LeastReach { get; init; } = 0.06;
    public int Rounds { get; init; } = 12;
    public int Seed { get; init; } = 1;
}

/// <summary>
/// The search: around the current version, pairs of nearby versions meet (every setting up or down at random, the second version the mirror
/// of the first), so each game tells something about every setting at once. The step that follows is played against the current version on
/// fresh draws and kept only if the sequential test says it is better. It ends after two refusals at the finest reach, or its rounds.
/// </summary>
public static class SelfPlaySearch
{
    /// <summary>
    /// Plays each meeting A against B as one pair on the search's next draw and yields A's scores in that order; null for a pair a crash
    /// spoiled. The reader may stop early: what is still being played is then dropped.
    /// </summary>
    public delegate IEnumerable<double?> Duel(IEnumerable<(BotTuning A, BotTuning B)> meetings);

    public sealed record Outcome(BotTuning Best, int Kept, int Pairs);

    public static Outcome Run(BotTuning start, IReadOnlyList<Knob> knobs, SearchPlan plan, Duel duel, Action<string> say)
    {
        if (!Knob.Sound(start)) throw new ArgumentException("the starting settings contradict each other");
        // Easy's FightOdds is 0, "no team fight", which no range holds.
        if (knobs.FirstOrDefault(k => k.Share(start) is < 0.0 or > 1.0) is { } outside) throw new ArgumentException($"{outside.Name} starts outside its range ({F(outside.Value(start))})");
        var random = new Random(plan.Seed);
        var (best, reach, kept, played, refused) = (start, plan.Reach, 0, 0, 0);
        for (var round = 1; round <= plan.Rounds; round++)
        {
            var differences = new List<double[]>();
            var scores = new List<double>();
            var meetings = Enumerable.Range(0, plan.Explore).Select(_ => Nearby(best, knobs, reach, random)).ToList();
            foreach (var (score, (up, down)) in duel(meetings).Zip(meetings))
            {
                played++;
                if (score is not { } said) continue;
                differences.Add(knobs.Select(k => k.Share(up) - k.Share(down)).ToArray());
                scores.Add(said);
            }
            if (scores.Count <= knobs.Count) throw new InvalidOperationException("too few games finished to learn from");
            var (worth, doubt) = SelfPlayStatistics.Slopes(differences, scores);
            say($"round {round}: reach {F(reach)}, " + string.Join(", ", knobs.Select((k, i) => $"{k.Name} {F(k.Value(best))} worth {F(worth[i])} +/- {F(doubt[i])}")));
            // A setting whose worth drowns in its own doubt stays put; the others move by how sure and how large they are.
            var step = worth.Select((w, i) => w * Math.Max(0.0, 1.0 - doubt[i] * doubt[i] / Math.Max(1e-12, w * w))).ToArray();
            var most = step.Max(Math.Abs);
            var next = best;
            for (var scale = most > 0.0 ? 1.5 * reach / most : 0.0; scale * most > 0.01; scale *= 0.5)
            {
                next = Knob.With(best, knobs, knobs.Select((k, i) => k.Share(best) + scale * step[i]).ToArray());
                if (Knob.Sound(next)) break;
                next = best;
            }
            var better = false;
            if (next != best)
            {
                say($"round {round}: try {Differences(best, next, knobs)}");
                var pairs = new List<double>();
                var verdict = Verdict.Open;
                foreach (var score in duel(Enumerable.Repeat((next, best), plan.Confirm)))
                {
                    played++;
                    if (score is not { } said) continue;
                    pairs.Add(said);
                    verdict = SelfPlayStatistics.Judge(pairs, plan.Edge).Verdict;
                    if (verdict != Verdict.Open) break;
                }
                better = verdict == Verdict.Better;
                say($"round {round}: {(better ? "KEPT" : verdict == Verdict.NotBetter ? "refused" : "refused, still open")} after {pairs.Count} pairs, mean {F(SelfPlayStatistics.Mean(pairs))}");
            }
            else say($"round {round}: nothing stands out of the noise");
            if (better) { best = next; kept++; refused = 0; continue; }
            refused = reach <= plan.LeastReach + 1e-9 ? refused + 1 : 0;
            reach = Math.Max(plan.LeastReach, reach / 2.0);
            if (refused >= 2) break;
        }
        return new Outcome(best, kept, played);
    }

    private static (BotTuning A, BotTuning B) Nearby(BotTuning at, IReadOnlyList<Knob> knobs, double reach, Random random)
    {
        for (var tries = 0; tries < 200; tries++)
        {
            var way = knobs.Select(_ => random.Next(2) == 0 ? -reach : reach).ToArray();
            var up = Knob.With(at, knobs, knobs.Select((k, i) => k.Share(at) + way[i]).ToArray());
            var down = Knob.With(at, knobs, knobs.Select((k, i) => k.Share(at) - way[i]).ToArray());
            if (Knob.Sound(up) && Knob.Sound(down)) return (up, down);
            if (tries % 20 == 19) reach *= 0.8;
        }
        throw new InvalidOperationException("no sound settings near the current ones");
    }

    public static string Differences(BotTuning from, BotTuning to, IReadOnlyList<Knob> knobs) =>
        string.Join(", ", knobs.Where(k => k.Value(from) != k.Value(to)).Select(k => $"{k.Name} {F(k.Value(from))} -> {F(k.Value(to))}")) is { Length: > 0 } said ? said : "no change";

    private static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
}

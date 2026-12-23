using System.Globalization;
using System.Text.Json;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tools.Diagnostics;

/// <summary>How one side of a game played as a team: what it set out to do together, what came of it, and the time and hands it gave to it.</summary>
/// <param name="Plans">Turrets, inhibitors, Dragons and Barons it went for with two or more, for five seconds or more.</param>
/// <param name="Done">Those that fell. <paramref name="Changed"/>: left for another aim; <paramref name="Beaten"/>: the fight there was lost.</param>
/// <param name="There">The mean share of those sent who were there together, at best.</param>
/// <param name="Bosses">Dragons and Barons it finished as a plan.</param>
/// <param name="Opening">Its first four finished aims, in order: how much games differ from each other.</param>
public sealed record SelfPlaySide(int Plans, int Done, int Changed, int Beaten, double There, double Seconds, int Bosses, string Opening, IReadOnlyList<string> Styles, BrainFairRow? Fair);

/// <summary>What <c>match simulate</c> tells beyond who won: both teams' play and the referee's count (<see cref="FairPlay"/>).</summary>
public sealed record SelfPlayLook(SelfPlaySide A, SelfPlaySide B)
{
    public static SelfPlayLook Read(string file, bool aIsOrder)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(file));
        var root = json.RootElement;
        var plans = root.TryGetProperty("Plans", out var rows) && rows.ValueKind == JsonValueKind.Array ? rows.Deserialize<List<BrainPlanRow>>()! : [];
        SelfPlaySide Side(string team)
        {
            var own = plans.Where(p => p.Team == team && (p.End == "done" || (p.Sent >= 2 && p.To - p.From >= 5.0))).ToList();
            var done = own.Where(p => p.End == "done").ToList();
            var styles = root.GetProperty("Seats").EnumerateArray().Where(s => s.GetProperty("Team").GetString() == team)
                .Select(s => s.TryGetProperty("Style", out var style) ? style.GetString() : null).OfType<string>().ToList();
            return new SelfPlaySide(own.Count, done.Count, own.Count(p => p.End == "changed"), own.Count(p => p.End == "beaten"),
                own.Count == 0 ? 0.0 : Math.Round(own.Average(p => Math.Min(1.0, p.There / Math.Max(1.0, p.Sent))), 3), Math.Round(own.Sum(p => p.To - p.From), 0),
                done.Count(p => p.Kind == "Boss"), string.Join(" > ", done.Take(4).Select(p => p.Target)), styles,
                root.TryGetProperty("Fair", out var fair) && fair.ValueKind == JsonValueKind.Object && fair.TryGetProperty(team, out var row) ? row.Deserialize<BrainFairRow>() : null);
        }
        return aIsOrder ? new SelfPlayLook(Side("Order"), Side("Chaos")) : new SelfPlayLook(Side("Chaos"), Side("Order"));
    }

    /// <summary>The series' summary, in lines.</summary>
    public static IEnumerable<string> Tell(IReadOnlyList<SelfPlayGame> games)
    {
        static string T(FormattableString text) => FormattableString.Invariant(text);
        var over = games.Where(g => g.AWon is not null).Select(g => g.Minutes).Order().ToList();
        if (over.Count > 0)
        {
            var mean = over.Average();
            yield return T($"length: median {over[over.Count / 2]:0.0} min, mean {mean:0.0}, spread {Math.Sqrt(over.Average(m => (m - mean) * (m - mean))):0.0}, shortest {over[0]:0.0}, longest {over[^1]:0.0}; {over.Count(m => m is >= 27.0 and <= 30.0)} of {games.Count} within 27 to 30, {over.Count(m => m > 40.0)} over 40, {games.Count - over.Count} not over at the cap");
        }
        var looks = games.Select(g => g.Look).OfType<SelfPlayLook>().ToList();
        if (looks.Count == 0) yield break;
        foreach (var (name, sides) in new[] { ("A", looks.Select(l => l.A).ToList()), ("B", looks.Select(l => l.B).ToList()) })
        {
            var plans = Math.Max(1, sides.Sum(s => s.Plans));
            yield return T($"team play {name}: {sides.Average(s => s.Plans):0.0} aims a game, {100.0 * sides.Sum(s => s.Done) / plans:0} % reached, {100.0 * sides.Sum(s => s.Changed) / plans:0} % left for another, {100.0 * sides.Sum(s => s.Beaten) / plans:0} % beaten off; {100.0 * sides.Sum(s => s.There * s.Plans) / plans:0} % of those sent were there together; {sides.Average(s => s.Bosses):0.00} Dragons and Barons a game");
            var openings = sides.Select(s => s.Opening).Where(o => o.Length > 0).ToList();
            var styles = sides.SelectMany(s => s.Styles).GroupBy(s => s).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}").ToList();
            yield return T($"variety {name}: {openings.Distinct().Count()} different openings in {openings.Count} games") + (styles.Count > 0 ? "; styles: " + string.Join(", ", styles) : "");
            var fair = sides.Select(s => s.Fair).OfType<BrainFairRow>().ToList();
            if (fair.Count == 0) continue;
            var wrong = fair.Sum(f => f.UnseenKnown + f.UnseenStruck + f.ShotsUnseen + f.TooQuick);
            yield return T($"fair play {name}: {(wrong == 0 ? "CLEAN" : "NOT CLEAN")}: of {fair.Sum(f => (long)f.Checked)} enemies shown, {fair.Sum(f => f.UnseenKnown)} unseen; {fair.Sum(f => f.UnseenStruck)} acts on an unseen enemy, {fair.Sum(f => f.ShotsUnseen)} unseen shots known, {fair.Sum(f => f.TooQuick)} of {fair.Sum(f => f.Reactions)} first acts under {FairPlay.Quickest} s (quickest {fair.Min(f => f.ReactionMin):0.00}, median {fair.Select(f => f.ReactionMedian).Order().ElementAt(fair.Count / 2):0.00}); busiest hand {fair.Max(f => f.ClicksAMinute):0} clicks a minute");
        }
    }
}

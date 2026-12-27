using System.Collections.Concurrent;
using System.Text.Json;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// One decision of a team after the lane phase, forty seconds from the last: what it could go for, each option in the numbers
/// <see cref="TeamChoiceRows.Columns"/> names, what its rules said and what it took.
/// </summary>
/// <param name="Would">The option the rules take; -1: none, the team keeps to its lanes.</param>
/// <param name="Chosen">The option taken, -1 as above.</param>
/// <param name="Drawn">Whether a draw took the place of the rules (<see cref="BotTuning.Lots"/>). What is drawn is held for thirty seconds, an option until it can be done.</param>
/// <param name="Probs">The chance each had before the draw: none, then the options in their order.</param>
public sealed record TeamChoiceRow(string Team, double Time, int Would, int Chosen, bool Drawn, IReadOnlyList<double> Probs, IReadOnlyList<double[]> Options,
    IReadOnlyList<string> Targets)
{
    /// <summary>When the team was no longer at it, and why: "held" (its thirty seconds were over), "fallen", "gone" (it could not be had any more), "defend", "changed", "open".</summary>
    public double Ended { get; set; }
    public string Why { get; set; } = "open";
}

public sealed record TeamChoiceRows(IReadOnlyList<string> Columns, IReadOnlyList<TeamChoiceRow> Rows);

/// <summary>
/// NOT RETAIL (owner, 24 December 2026: machine learning of quality is the end of the bots' rework). The one place where what was learned from the bots' own
/// games enters their play: a small network that says how much better an option of the team is than keeping to the lanes, in chances to win. It is told what the
/// team knows and nothing else.
/// </summary>
public sealed class TeamAdvice
{
    private static readonly ConcurrentDictionary<string, TeamAdvice> Read = new();
    private readonly int[] _columns;
    private readonly double[] _mean, _scale;
    private readonly double _clip;

    /// <summary>How far off its word may be: the rules stand unless it says more than that against them. 0: it is taken at its word.</summary>
    public double Doubt { get; }

    private readonly (double[][] Weights, double[] Bias)[] _layers;

    /// <summary>
    /// The one of that name the server carries ("gen-5"), or the file at <paramref name="path"/>, read once; it throws on one that is not fit for a match.
    /// </summary>
    public static TeamAdvice Of(string path) => Read.GetOrAdd(path, asked =>
    {
        using var carried = typeof(TeamAdvice).Assembly.GetManifestResourceStream($"team-advice/{asked}");
        if (carried is null) return new TeamAdvice(File.ReadAllText(Path.GetFullPath(asked, AppContext.BaseDirectory)));
        using var reader = new StreamReader(carried);
        return new TeamAdvice(reader.ReadToEnd());
    });

    public TeamAdvice(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.GetProperty("kind").GetString() != "amberline team advice") throw new InvalidDataException("not a team advice file");
        if (!root.GetProperty("fair_in_a_match").GetBoolean()) throw new InvalidDataException("this advice knows more than a team may");
        _columns = root.GetProperty("features").EnumerateArray().Select(name => TeamMind.OptionColumns.IndexOf(name.GetString()!)).ToArray();
        if (_columns.Contains(-1)) throw new InvalidDataException("a feature the bots do not give");
        double[] Numbers(JsonElement e) => e.EnumerateArray().Select(v => v.GetDouble()).ToArray();
        (_mean, _scale, _clip) = (Numbers(root.GetProperty("mean")), Numbers(root.GetProperty("scale")), root.GetProperty("clip").GetDouble());
        // Weights as numpy keeps them: a row for each number that comes in, a column for each that goes out.
        _layers = root.GetProperty("layers").EnumerateArray()
            .Select(layer => (layer.GetProperty("weights").EnumerateArray().Select(Numbers).ToArray(), Numbers(layer.GetProperty("bias")))).ToArray();
        Doubt = root.TryGetProperty("doubt", out var doubt) ? doubt.GetDouble() : 0.0;
        var width = _columns.Length;
        if (_mean.Length != width || _scale.Length != width || _layers.Length == 0) throw new InvalidDataException("sizes that do not fit");
        foreach (var (weights, bias) in _layers)
        {
            if (weights.Length != width || weights.Any(row => row.Length != bias.Length)) throw new InvalidDataException("sizes that do not fit");
            width = bias.Length;
        }
        if (width != 1) throw new InvalidDataException("more than one word");
    }

    public double Advantage(double[] option)
    {
        var x = new double[_columns.Length];
        for (var i = 0; i < x.Length; i++) x[i] = Math.Clamp((option[_columns[i]] - _mean[i]) / Math.Max(1e-9, _scale[i]), -_clip, _clip);
        for (var layer = 0; layer < _layers.Length; layer++)
        {
            var (weights, bias) = _layers[layer];
            var y = (double[])bias.Clone();
            for (var i = 0; i < x.Length; i++)
                if (x[i] != 0.0)
                    for (var j = 0; j < y.Length; j++) y[j] += x[i] * weights[i][j];
            if (layer < _layers.Length - 1)
                for (var j = 0; j < y.Length; j++) y[j] = Math.Max(0.0, y[j]);
            x = y;
        }
        return x[0];
    }
}

public sealed partial class TeamMind
{
    /// <summary>What an option is told in: the match as the team knows it (the same for all options of a decision), then the option.</summary>
    public static readonly List<string> OptionColumns =
    [
        "minute", "lead", "window", "ourAlive", "theirAlive", "theirInSight", "ourTurrets", "theirTurrets", "ourInhibitors", "theirInhibitors", "baronOnUs",
        "turret", "inhibitor", "nexus", "dragon", "baron", "base", "middle", "worth", "health", "arrive", "done", "waveCount", "waveEta", "going", "answer", "hidden",
        "edge", "needed", "covered", "bare", "part", "current", "score", "allowed",
    ];

    /// <summary>Whether the decisions are kept for the simulation's report.</summary>
    public bool Records { get; init; }

    private readonly TeamAdvice? _advice = tuning?.Advice is { Length: > 0 } path ? TeamAdvice.Of(path) : null;
    /// <summary>After the lane phase on the Rift, and on the Twisted Treelines, whose teams choose between the same kinds of options.</summary>
    private bool Watched => (_steady || _three) && (Records || _advice is not null);
    private static readonly int EdgeAt = OptionColumns.IndexOf("edge"), NeededAt = OptionColumns.IndexOf("needed"), AllowedAt = OptionColumns.IndexOf("allowed"), DoneAt = OptionColumns.IndexOf("done");

    private readonly List<TeamChoiceRow> _choices = new();
    private readonly List<(Errand Kind, uint Target, string Name, double[] Facts)> _options = new();

    public IReadOnlyList<TeamChoiceRow> ChoicesSoFar(double now)
    {
        if (_choices.Count > 0 && _choices[^1] is { Why: "open" } last) last.Ended = Math.Round(now, 1);
        return _choices;
    }

    // ---- The draw, for games to learn from ----

    private const double Slot = 40.0, Held = 30.0, HeldAtMost = 120.0;

    /// <summary>The option a draw imposes until then; a target of 0: none.</summary>
    private (Errand Kind, uint Target, double Until)? _forced;
    private double _missing = -1.0;
    private int _slot = -1;

    /// <summary>The nth draw of this team's decisions: it knows the match's draw, the team and the decision's number, nothing of how the match stands.</summary>
    private double Drawn(int slot, uint nth) => BotStyle.Roll(unchecked(Draw * 31u + (uint)_team * 7919u + 1u), unchecked((uint)slot * 8u + nth));

    /// <summary>
    /// The rules' choice; and, every forty seconds in games played to learn from, with the chance <see cref="BotTuning.Lots"/> a draw instead: half the time none,
    /// half the time one of those the rules take or would take with slightly better odds. What is drawn is held for thirty seconds, an option until it can be done:
    /// one given up on the way would only show what the walk costs.
    /// </summary>
    private void Decide(Observation o, List<UnitView> fit, List<LaneNow> lanes, ref Dictionary<uint, Orders> orders, ref HashSet<uint> free)
    {
        if (!Watched || !Records)
        {
            Weigh(o, fit, lanes, orders, free);
            return;
        }
        var defending = orders.Values.Count(order => order.Kind == Errand.Defend) >= 2;
        if (_forced is { } forced)
        {
            var why = forced.Target != 0 && Left(o, forced.Kind, forced.Target, 1.0).Done ? "fallen" : defending ? "defend" : o.Time >= forced.Until ? "held" : "";
            if (why.Length == 0)
            {
                Weigh(o, fit, lanes, orders, free);
                if (_ending || forced.Target == 0 || Called(orders) == (forced.Kind, forced.Target)) _missing = -1.0;
                else if (_missing < 0.0) _missing = o.Time;
                if (_missing < 0.0 || o.Time - _missing < 4.0) return;
                why = "gone";
            }
            (_choices[^1].Why, _choices[^1].Ended) = (why, Math.Round(o.Time, 1));
            (_forced, _missing) = (null, -1.0);
        }
        var before = (_press, _pressLane, _pressWorth, _pressUntil, _pressSure, _pressBare, _ending, _groupLane, _groupSince, _boss, _bossUntil, _bossSure);
        // The rules work on the team's own sets, not on copies: a copy may list the same heroes in another order, which now and then changed a match.
        var (untouched, unsent) = (new Dictionary<uint, Orders>(orders), new HashSet<uint>(free));
        Weigh(o, fit, lanes, orders, free);
        var would = Called(orders) is { } called ? _options.FindIndex(x => (x.Kind, x.Target) == called) : -1;
        if (_choices.Count > 0 && _choices[^1] is { Why: "open" } last && Taken(last) != (would < 0 ? "" : _options[would].Name))
            (last.Why, last.Ended) = ("changed", Math.Round(o.Time, 1));
        var slot = (int)Math.Floor((o.Time + Slot * Drawn(0, 7)) / Slot);
        if (slot != _slot && !defending && !_ending && _options.Count > 0)
        {
            _slot = slot;
            var can = Enumerable.Range(0, _options.Count).Where(i => Within(_options[i].Facts)).ToList();
            var explore = can.Count > 0 ? _tuning.Lots : 0.0;
            var probs = new double[_options.Count + 1];
            probs[would + 1] += 1.0 - explore;
            probs[0] += explore / 2.0;
            foreach (var i in can) probs[i + 1] += explore / 2.0 / can.Count;
            var drawn = Drawn(slot, 1) < explore;
            var chosen = !drawn ? would : Drawn(slot, 2) < 0.5 ? -1 : can[Math.Min(can.Count - 1, (int)(Drawn(slot, 3) * can.Count))];
            if (_choices.Count > 0 && _choices[^1] is { Why: "open" } old) (old.Why, old.Ended) = ("held", Math.Round(o.Time, 1));
            _choices.Add(new TeamChoiceRow(_team.ToString(), Math.Round(o.Time, 1), would, chosen, drawn, probs.Select(p => Math.Round(p, 4)).ToList(),
                _options.Select(x => x.Facts).ToList(), _options.Select(x => x.Name).ToList()));
            if (drawn)
            {
                _forced = chosen < 0 ? (Errand.None, 0u, o.Time + Held) : (_options[chosen].Kind, _options[chosen].Target, o.Time + Math.Clamp(_options[chosen].Facts[DoneAt] + 15.0, Held, HeldAtMost));
                if (chosen != would)
                {
                    (_press, _pressLane, _pressWorth, _pressUntil, _pressSure, _pressBare, _ending, _groupLane, _groupSince, _boss, _bossUntil, _bossSure) = before;
                    (orders, free) = (untouched, unsent);
                    Weigh(o, fit, lanes, orders, free);
                }
            }
        }

        static string Taken(TeamChoiceRow row) => row.Chosen < 0 ? "" : row.Targets[row.Chosen];
    }

    /// <summary>What a draw or what was learned may take: what the rules allow, and what they would allow with slightly better odds, if it can be done in time.</summary>
    private bool Within(double[] facts) => facts[AllowedAt] > 0.0 || facts[EdgeAt] >= facts[NeededAt] - _tuning.AdviceBolder && facts[DoneAt] < 120.0;

    // ---- An option weighed ----

    /// <summary>
    /// One option: kept for the record, and its score as what was learned, or a draw, makes it; 0: not to be taken. Without either it is the score given.
    /// </summary>
    private double Weighed(Errand kind, uint target, string name, bool allowed, double score, Func<double[]> facts)
    {
        if (!Watched) return allowed ? score : 0.0;
        var told = facts();
        (told[^2], told[^1]) = (Math.Round(Math.Log(Math.Max(1e-6, score)), 3), allowed ? 1.0 : 0.0);
        if (_advice is not null)
        {
            // What was learned may take one the settings would not, by a margin of odds, and drops one that is worse than nothing, both only when it is sure enough.
            var better = _advice.Advantage(told);
            allowed = better > (allowed ? -_advice.Doubt : _advice.Doubt) && Within(told);
            score *= Math.Exp(Math.Clamp(better * _tuning.AdviceWeight, -3.0, 3.0));
            told[^1] = allowed ? 1.0 : 0.0;
        }
        _options.Add((kind, target, name, told));
        if (_forced is { } forced) return (forced.Kind, forced.Target) == (kind, target) ? Math.Max(score, 0.001) : 0.0;
        return allowed ? score : 0.0;
    }

    private double[] Match(Observation o, params ReadOnlySpan<double> option)
    {
        int Up(bool ours, UnitKind kind) => o.Structures.Count(s => !s.Dead && s.Kind == kind && (s.Team == _team) == ours && !s.Guardian && !s.Shrine);
        var all = new double[OptionColumns.Count];
        double[] match =
        [
            o.Time / 60.0, Lead, Math.Min(60.0, Window), o.Allies.Count(a => !a.Dead) + (o.Self.Unit.Dead ? 0 : 1), _foes.Values.Count(t => !t.Dead),
            o.Enemies.Count(e => !e.Dead && e.Kind == UnitKind.Hero), Up(true, UnitKind.Turret), Up(false, UnitKind.Turret), Up(true, UnitKind.Inhibitor),
            Up(false, UnitKind.Inhibitor), Empowered(o.Self.Buffs) || o.Allies.Any(a => !a.Dead && Empowered(a.Buffs)) ? 1.0 : 0.0,
        ];
        match.CopyTo(all, 0);
        option.CopyTo(all.AsSpan(match.Length));
        for (var i = 0; i < all.Length; i++) all[i] = double.IsNaN(all[i]) ? 0.0 : Math.Round(Math.Clamp(all[i], -200.0, 200.0), 3);
        return all;
    }
}

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL (owner, 22 December 2026: "less of a mess, more logical"). One voice for the bots of a team. Each bot said what it did itself: a
/// game had over a hundred lines, "Focus" at every blow, "group bot" and "everyone defend bot" seconds apart. Now a line goes out only when a person of the team
/// reads it, when it helps them, and when nothing more pressing was just said: an answer to a person, an alert, the team's plan once it
/// stands, and now and then a fact worth knowing. In a fight only answers and alerts.
/// </summary>
public sealed class TeamVoice
{
    public enum Rank { Never, Fact, Plan, Alert, Answer }

    private const double FactEvery = 30.0, PlanEvery = 20.0, SamePlan = 90.0, AlertEvery = 10.0, SameAlert = 45.0, SameAnswer = 15.0, FactLasts = 12.0,
        AfterAny = 4.0;

    private readonly Dictionary<string, double> _said = new();
    private double _lastAny = -100.0, _lastFact = -100.0, _lastPlan = -100.0, _lastAlert = -100.0;
    private (string Key, string Text, ulong Speaker, double Until)? _fact;

    /// <summary>What a bot's own line is to its team. The team's plan is told by its mind (<paramref name="minded"/>), not by each bot.</summary>
    public static Rank RankOf(string key, bool minded, bool personNear)
    {
        if (key == "cancel" || key == "ping" || key.StartsWith("request", StringComparison.Ordinal) || key.StartsWith("order-", StringComparison.Ordinal)) return Rank.Answer;
        if (key is "outnumbered" or "skyfall" or "paranoia" or "egg") return personNear ? Rank.Alert : Rank.Never;
        if (key is "gank" or "help" or "give-up") return personNear ? Rank.Fact : Rank.Never;
        if (key.StartsWith("flash-", StringComparison.Ordinal)) return personNear ? Rank.Fact : Rank.Never;
        if (key.StartsWith("mia-", StringComparison.Ordinal) || key.StartsWith("gank-call-", StringComparison.Ordinal)) return Rank.Fact;
        if (!minded && (key.StartsWith("plan-", StringComparison.Ordinal) || key.StartsWith("go-", StringComparison.Ordinal))) return Rank.Plan;
        return Rank.Never;
    }

    /// <summary>Whether a line goes out now. A fact that comes at a bad moment waits a few seconds for a better one (<see cref="Waiting"/>).</summary>
    public bool Lets(Rank rank, string key, string text, ulong speaker, double now, bool fighting)
    {
        var since = _said.TryGetValue(rank == Rank.Answer ? text : key, out var at) ? now - at : 1e9;
        var yes = rank switch
        {
            Rank.Answer => since >= SameAnswer,
            Rank.Alert => since >= SameAlert && now - _lastAlert >= AlertEvery,
            Rank.Plan => !fighting && since >= SamePlan && now - _lastPlan >= PlanEvery && now - _lastAny >= AfterAny,
            Rank.Fact => !fighting && since >= SamePlan && now - _lastFact >= FactEvery && now - _lastAny >= AfterAny,
            _ => false,
        };
        if (!yes)
        {
            if (rank == Rank.Fact && since >= SamePlan && now - _lastFact >= FactEvery - FactLasts) _fact = (key, text, speaker, now + FactLasts);
            return false;
        }
        _said[rank == Rank.Answer ? text : key] = _lastAny = now;
        if (rank == Rank.Plan) _lastPlan = now;
        else if (rank == Rank.Alert) _lastAlert = now;
        else if (rank == Rank.Fact) _lastFact = now;
        return true;
    }

    /// <summary>The fact kept back, once it may be said; it is dropped when it is old.</summary>
    public (ulong Speaker, string Text)? Waiting(double now, bool fighting)
    {
        if (_fact is not { } fact) return null;
        if (now > fact.Until) { _fact = null; return null; }
        if (fighting || now - _lastFact < FactEvery || now - _lastAny < AfterAny) return null;
        _fact = null;
        return Lets(Rank.Fact, fact.Key, fact.Text, fact.Speaker, now, fighting) ? (fact.Speaker, fact.Text) : null;
    }
}

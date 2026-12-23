namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL (owner, 23 December 2026: "different styles and personalities, with habits and preferences, so that no game looks like the one before").
/// How a player likes to play, each trait from -1 to 1 and 0 the plain player of the profile. A style leans on the profile's own numbers
/// (<see cref="Lean"/>); it makes nobody quicker, stronger or better informed. A bot draws its style at the start of a match, some champions
/// lending themselves to some styles more than to others; <see cref="BotTuning.Style"/> names one instead, <see cref="BotTuning.StyleStrength"/> says
/// how far it leans.
/// </summary>
/// <param name="Aggression">Goes in on less, stays in longer, comes back to a trade sooner.</param>
/// <param name="Greed">Minions before company.</param>
/// <param name="Roam">Comes from farther for a fight.</param>
/// <param name="Patience">Keeps its mana and its ultimate for the right moment.</param>
/// <param name="Objectives">As its team's caller: Dragon and Baron rather than turrets.</param>
public sealed record BotStyle(string Name, double Aggression = 0.0, double Greed = 0.0, double Roam = 0.0, double Patience = 0.0, double Objectives = 0.0)
{
    public static readonly IReadOnlyList<BotStyle> All =
    [
        new("steady"),
        new("aggressive", Aggression: 1.0, Greed: -0.3, Roam: 0.3, Patience: -0.6),
        new("careful", Aggression: -0.8, Greed: 0.3, Patience: 0.5, Objectives: 0.3),
        new("opportunist", Aggression: 0.3, Roam: 0.6, Patience: 0.8, Objectives: 0.6),
        new("farmer", Aggression: -0.2, Greed: 1.0, Roam: -0.5, Patience: 0.2, Objectives: -0.4),
        new("roamer", Aggression: 0.4, Greed: -0.6, Roam: 1.0, Objectives: 0.2),
    ];

    /// <summary>The style a tuning asks for: one by its name, "none", or (empty) one drawn from <paramref name="draw"/> for this class of champion.</summary>
    public static BotStyle? For(BotTuning tuning, uint draw, ChampionClass? kind)
    {
        if (!tuning.Rework || tuning.Style.Equals("none", StringComparison.OrdinalIgnoreCase)) return null;
        if (tuning.Style.Length > 0) return All.FirstOrDefault(s => s.Name.Equals(tuning.Style, StringComparison.OrdinalIgnoreCase));
        // steady, aggressive, careful, opportunist, farmer, roamer
        double[] weights = kind switch
        {
            ChampionClass.Marksman => [2, 2, 2, 1, 3, 0.5],
            ChampionClass.Support => [2, 1.5, 2, 2, 0, 2],
            ChampionClass.Tank => [2, 2, 1.5, 1, 1, 1.5],
            ChampionClass.Fighter => [2, 3, 1, 1, 2, 1],
            _ => [2, 2, 1.5, 2, 1.5, 1.5],
        };
        var left = Roll(draw, 1) * weights.Sum();
        for (var i = 0; i < weights.Length; i++)
            if ((left -= weights[i]) < 0.0) return All[i];
        return All[0];
    }

    /// <summary>The profile's numbers as this player reads them, within their own bounds.</summary>
    public BotTuning Lean(BotTuning t)
    {
        var (a, p, r) = (Aggression * t.StyleStrength, Patience * t.StyleStrength, Roam * t.StyleStrength);
        return t with
        {
            ThreatHealth = Math.Clamp(t.ThreatHealth - 0.06 * a, 0.2, 0.7),
            AllinHealthFloor = Math.Clamp(t.AllinHealthFloor - 0.05 * a, 0.05, 0.5),
            BurstShare = Math.Clamp(t.BurstShare - 0.07 * a + 0.04 * p, 0.4, 1.2),
            FightOdds = Math.Clamp(t.FightOdds + 0.15 * a, 0.8, 2.0),
            FightReach = Math.Clamp(t.FightReach + 200.0 * r, 200.0, 1200.0),
            TradePause = Math.Max(0.0, t.TradePause * (1.0 - 0.4 * a)),
            TradePauseSpread = Math.Max(0.5, t.TradePauseSpread * (1.0 - 0.3 * a)),
            TradeWaveCost = Math.Clamp(t.TradeWaveCost + 0.1 * a, 0.1, 0.8),
            RetreatLow = Math.Clamp(t.RetreatLow - 0.04 * a, 0.1, 0.45),
            OutnumberedHealth = Math.Clamp(t.OutnumberedHealth - 0.08 * a, 0.3, 0.9),
            PokeHealth = Math.Clamp(t.PokeHealth - 0.05 * a, 0.15, 0.6),
            ManaReserve = Math.Clamp(t.ManaReserve + 0.08 * p, 0.0, 0.4),
            UltBelow = Math.Clamp(t.UltBelow - 0.12 * p, 0.3, 1.0),
        };
    }

    /// <summary>A number in [0, 1) from a seed, the <paramref name="nth"/> of its row.</summary>
    internal static double Roll(uint seed, uint nth)
    {
        var h = unchecked((seed ^ nth * 0x9E3779B9u) * 2654435761u);
        h ^= h >> 15;
        h = unchecked(h * 2246822519u);
        h ^= h >> 13;
        return (h & 0xFFFFFF) / (double)0x1000000;
    }
}

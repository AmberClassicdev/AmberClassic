namespace Amberline.Simulation.Maps.TowerDefense.Rules;

/// <summary>
/// Monsters a duel's player buys for the other field. The price also raises the buyer's income for the rest of the game, so each wave asks the
/// same question: towers now, or gold later and trouble for the other.
/// </summary>
/// <param name="FromWave">The first wave it can be bought on.</param>
/// <param name="HealthShare">All of its monsters' health together, as a part of the current wave's.</param>
/// <param name="PriceShare">Its price, as a part of the current wave's purse.</param>
/// <param name="IncomeShare">The income it adds, paid on each later wave, as a part of the price.</param>
/// <param name="PerWave">How many of it one player can buy during one wave.</param>
public sealed record TdSend(string Id, string Kind, int Count, int FromWave, double HealthShare, double PriceShare, double IncomeShare,
    int PerWave)
{
    // The hard ones to stop pay the least.
    public static IReadOnlyList<TdSend> All { get; } =
    [
        new("send_grunts", TdEnemyKinds.Grunt, 5, 2, 0.12, 0.20, 0.10, 3),
        new("send_runners", TdEnemyKinds.Runner, 5, 4, 0.10, 0.20, 0.09, 3),
        new("send_swarm", TdEnemyKinds.Swarmling, 12, 6, 0.14, 0.25, 0.09, 2),
        new("send_armored", TdEnemyKinds.Armored, 3, 8, 0.15, 0.30, 0.08, 2),
        new("send_warded", TdEnemyKinds.Warded, 3, 10, 0.15, 0.30, 0.08, 2),
        new("send_phantoms", TdEnemyKinds.Phantom, 4, 14, 0.12, 0.30, 0.07, 2),
        new("send_flyers", TdEnemyKinds.Flyer, 4, 16, 0.14, 0.30, 0.07, 2),
        new("send_carrier", TdEnemyKinds.Carrier, 1, 20, 0.18, 0.35, 0.07, 1),
        new("send_boss", TdEnemyKinds.BossJuggernaut, 1, 25, 0.50, 0.90, 0.04, 1),
    ];

    public static TdSend Get(string id) =>
        All.FirstOrDefault(send => send.Id == id) ?? throw new ArgumentException($"Unknown Tower Defense send '{id}'.", nameof(id));

    /// <summary>What the defender earns for killing all of it, as a part of its price.</summary>
    public const double BountyShare = 0.25;

    public int Price(int wave) => Math.Max(5, (int)Math.Round(TdBalance.Purse(wave) * PriceShare / 5) * 5);

    public int Income(int wave) => Math.Max(1, (int)Math.Round(Price(wave) * IncomeShare));
}

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

/// <summary>
/// A tower that stays grows: a rank after a number of waves it took part in. Waves and not kills, for the towers that help the others never
/// kill. Sold, a tower loses its ranks; a fusion keeps the better of the two.
/// </summary>
public static class TowerRanks
{
    /// <summary>The waves each rank asks for.</summary>
    public static IReadOnlyList<int> Waves { get; } = [4, 10, 18];

    /// <summary>What one rank adds to the damage and to the gold the tower makes, and to its reach.</summary>
    public const double Strength = 0.06, Reach = 0.03;

    public static int Of(int waves) => Waves.Count(asked => waves >= asked);

    /// <summary>The waves left before the next rank; null at the last.</summary>
    public static int? Missing(int waves) => Of(waves) is var rank && rank < Waves.Count ? Waves[rank] - waves : null;

    public static void Apply(TowerStats stats, int rank)
    {
        if (rank == 0) return;
        stats.Scale(TowerStat.Damage, 1.0 + Strength * rank);
        stats.Scale(TowerStat.Income, 1.0 + Strength * rank);
        stats.Scale(TowerStat.Range, 1.0 + Reach * rank);
        stats.Scale(TowerStat.AuraRange, 1.0 + Reach * rank);
    }
}

namespace Amberline.Simulation.Maps.TowerDefense.Rules;

public enum TdDifficultyId
{
    Easy,
    Normal,
    Hard,
    Extreme,
}

/// <param name="Waves">The waves to clear for the victory; the endless waves follow it.</param>
/// <param name="Lives">The team's lives at the start.</param>
/// <param name="HealthFactor">On every enemy's health.</param>
/// <param name="SpeedFactor">On every enemy's speed.</param>
public sealed record TdDifficulty(TdDifficultyId Id, int Waves, int Lives, double HealthFactor, double SpeedFactor)
{
    public static TdDifficulty Easy { get; } = new(TdDifficultyId.Easy, 20, 100, 0.8, 0.95);
    public static TdDifficulty Normal { get; } = new(TdDifficultyId.Normal, 40, 75, 1.0, 1.0);
    public static TdDifficulty Hard { get; } = new(TdDifficultyId.Hard, 60, 50, 1.15, 1.05);
    public static TdDifficulty Extreme { get; } = new(TdDifficultyId.Extreme, 60, 1, 1.3, 1.1);

    public static IReadOnlyList<TdDifficulty> All { get; } = [Easy, Normal, Hard, Extreme];
}

/// <summary>
/// The numbers of the mode. The enemies' health follows the gold: a wave's health is what the gold given so far can kill when it is well
/// spent (<see cref="DamagePerGold"/>), times a <see cref="Pressure"/> that rises. So the towers' prices and damage have one figure to agree on
/// with the waves, and a change to the income moves the health with it.
/// </summary>
public static class TdBalance
{
    public const int MaxCoopPlayers = 5;
    public const int StartingGold = 650;
    public const double PreparationSeconds = 45;
    public const double WaveSeconds = 42;
    /// <summary>What a boss wave adds before the next one.</summary>
    public const double BossExtraSeconds = 20;
    public const int BossEvery = 10;

    /// <summary>The part of a wave's purse that calling the next wave with the whole countdown left pays.</summary>
    public const double EarlyCallShare = 0.15;

    public const double InterestRate = 0.05;

    /// <summary>The most interest one wave pays, as a part of its purse.</summary>
    public const double InterestCapShare = 0.2;

    /// <summary>The part of the purse that is paid for the wave itself, when it starts; the rest is on the enemies.</summary>
    public const double WaveBonusShare = 0.3;

    /// <summary>
    /// A wave's health for one to five players, against one player's. Up to three it grows a little less than the players, whose towers share
    /// the good places; from four, their blasts and slows on the same crowd are worth more than their gold.
    /// </summary>
    private static readonly double[] HealthOfPlayers = [1.0, 1.9, 2.8, 4.5, 5.9];

    /// <summary>What each more player adds to the number of enemies; the rest of the health goes on each of them.</summary>
    public const double CountPerExtraPlayer = 0.25;

    /// <summary>The growth of the health per endless wave, over what the gold follows.</summary>
    public const double EndlessGrowth = 1.06;

    /// <summary>The gold each player can earn on a wave: its bonus and its enemies.</summary>
    public static int Purse(int wave)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(wave, 1);
        return 100 + 10 * wave;
    }

    /// <summary>The gold a player had in all when the wave starts, without interest or early calls.</summary>
    public static double GoldBefore(int wave)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(wave, 1);
        double before = wave - 1;
        return StartingGold + 100 * before + 5 * before * (before + 1);
    }

    /// <summary>
    /// The health one gold of towers stops on an ordinary wave, armor included: more later, for the upgraded towers are worth more than the
    /// first ones. From a simulation of the real towers (towers.json) and players of average skill on the three maps.
    /// </summary>
    public static double DamagePerGold(int wave) => 4.0 + 0.1 * (wave - 1);

    /// <summary>The part of the well-spent gold's damage a wave asks for: 0.45 on the first, 0.8 on the difficulty's last.</summary>
    public static double Pressure(int wave, TdDifficulty difficulty)
    {
        double progress = Math.Min(1.0, (wave - 1) / (double)(difficulty.Waves - 1));
        return 0.45 + 0.35 * progress;
    }

    /// <summary>
    /// On every wave since the players' units only build: their champions dealt about a quarter of the damage. Simulated on the spirals in
    /// normal, one and two players win as often with it as they did with a champion.
    /// </summary>
    public const double WithoutChampion = 0.86;

    /// <summary>
    /// What the towers' ranks, the marked places and the reactions add to the damage, taken back on the health: nothing on the first wave, all of
    /// it from the wave on which the first towers have their last rank. Simulated on the three maps, one to three players win about as often as
    /// before them.
    /// </summary>
    public const double RanksAndSpots = 0.28;
    private const int RanksFull = 20;

    private static double Growth(int wave) => 1 + RanksAndSpots * Math.Min(1.0, (wave - 1) / (double)(RanksFull - 1));

    /// <summary>The whole health of a wave of ordinary enemies, for one field of <paramref name="players"/>; see <see cref="TdEnemyKind.HealthFactor"/>.</summary>
    public static double WaveHealth(int wave, TdDifficulty difficulty, int players)
    {
        double endless = Math.Pow(EndlessGrowth, Math.Max(0, wave - difficulty.Waves));
        return DamagePerGold(wave) * GoldBefore(wave) * Pressure(wave, difficulty) * difficulty.HealthFactor * endless
            * HealthOfPlayers[players - 1] * WithoutChampion * Growth(wave);
    }

    public static double CountFactor(int players) => 1 + CountPerExtraPlayer * (players - 1);

    public static bool IsBossWave(int wave) => wave % BossEvery == 0;

    public static double SecondsUntilNext(int wave) => WaveSeconds + (IsBossWave(wave) ? BossExtraSeconds : 0);
}

using Amberline.Simulation.Maps.TowerDefense.Rules;

namespace Amberline.Simulation.Maps.TowerDefense.Hero;

/// <summary>The numbers that keep every champion useful and none ridiculous. No engine in here.</summary>
public static partial class HeroBalance
{
    /// <summary>The part of a wave's health the player's champion should deal; the towers do the rest.</summary>
    public const double Share = 0.25;

    /// <summary>The part of the time a champion has an enemy to hit. On six real waves ("match td-champions --waves"), 18 champions
    /// standing at one place took 23 % of the health on average, from 13 % (Vladimir) to 40 % (Janna).</summary>
    public const double Busy = 0.6;

    /// <summary>Levels the three columns of the table were measured at.</summary>
    private static readonly int[] MeasuredAt = [6, 11, 18];

    /// <summary>
    /// What a champion's damage is multiplied by: first towards what the middle champion deals at that level, then so that it is
    /// <see cref="Share"/> of the wave. The wave's health is the rules' own for a normal game: a harder one is harder for the champion too.
    /// </summary>
    public static double Coefficient(string champion, int level, int wave) => Evening(champion, level) * Power(level, wave);

    /// <summary>A weak champion's is above one, a strong one's below.</summary>
    public static double Evening(string champion, int level) =>
        Table.TryGetValue(champion, out var row) ? At(row.Early, row.Middle, row.Late, level) : 1.0;

    public static double Power(int level, int wave)
    {
        wave = Math.Max(1, wave);
        var wanted = Share / Busy * TdBalance.WaveHealth(wave, TdDifficulty.Normal, 1) / TdBalance.SecondsUntilNext(wave);
        return wanted / At(Middle.Early, Middle.Middle, Middle.Late, level);
    }

    private static double At(double early, double middle, double late, int level)
    {
        if (level <= MeasuredAt[0]) return early;
        if (level >= MeasuredAt[2]) return late;
        return level <= MeasuredAt[1]
            ? Between(early, middle, (level - MeasuredAt[0]) / (double)(MeasuredAt[1] - MeasuredAt[0]))
            : Between(middle, late, (level - MeasuredAt[1]) / (double)(MeasuredAt[2] - MeasuredAt[1]));
    }

    private static double Between(double from, double to, double share) => from + (to - from) * share;

    /// <summary>Targets a spell hits at full strength.</summary>
    public const int FullTargets = 4;

    /// <summary>What the nth enemy hit by the same spell takes: all of it for the first four, then 4/5, 4/6, 4/7…</summary>
    public static double AreaShare(int target) => target <= FullTargets ? 1.0 : FullTargets / (double)target;

    public const int StartingLevel = 3;

    /// <summary>The champion's level once a wave is over: 18 when three quarters of the waves are.</summary>
    public static int LevelAfter(int wave, int waves = 40) =>
        Math.Clamp(StartingLevel + (int)Math.Ceiling(wave * (18 - StartingLevel) / (waves * 0.75)), StartingLevel, 18);

    // The enemies that strike back.

    public const double RespawnSeconds = 8.0;
    public const double StrikeEvery = 2.0;
    public const double StrikeRange = 600.0;

    /// <summary>Physical damage of one strike on a champion, before its armor. Zero for the enemies that only walk.</summary>
    public static double Strike(string kind, int level) => (60.0 + 35.0 * level) * kind switch
    {
        TdEnemyKinds.Carrier => 0.3,
        _ => kind.StartsWith("boss", StringComparison.Ordinal) ? 1.0 : 0.0,
    };
}

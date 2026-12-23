namespace Amberline.Simulation.Maps.TowerDefense.Hero;

/// <summary>The numbers that keep every champion useful and none ridiculous. No engine in here.</summary>
public static partial class HeroBalance
{
    /// <summary>Levels the three columns of the table were measured at.</summary>
    private static readonly int[] MeasuredAt = [6, 11, 18];

    /// <summary>What a champion's damage is multiplied by at a level: read between the measured levels.</summary>
    public static double Coefficient(string champion, int level)
    {
        if (!Table.TryGetValue(champion, out var row)) return 1.0;
        if (level <= MeasuredAt[0]) return row.Early;
        if (level >= MeasuredAt[2]) return row.Late;
        return level <= MeasuredAt[1]
            ? Between(row.Early, row.Middle, (level - MeasuredAt[0]) / (double)(MeasuredAt[1] - MeasuredAt[0]))
            : Between(row.Middle, row.Late, (level - MeasuredAt[1]) / (double)(MeasuredAt[2] - MeasuredAt[1]));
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
}

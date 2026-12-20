namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150 (Riot 150/151 replays, 20 December 2026): a buff that runs out is removed on its holder's next update pass, and the passes
/// come one 0.25 s interval after the last run, on the first step past it (8 steps of 1/30 s here, 0.26 s at Riot). A buff of d seconds
/// therefore lives d to d + one pass: Brand's 0.5 s Pillar of Flame blew up 0.53 to 0.76 s after it was placed, a 5.1 s buff lived
/// 5.14 to 5.37 s. The checks of a duration read that window.
/// </summary>
internal static class HolderPass150
{
    /// <summary>One pass on the 30 Hz step (8 steps).</summary>
    public const double Lag = 8.0 / 30.0;

    /// <summary>
    /// Asserts that <paramref name="actual"/> is the duration <paramref name="expected"/> ended on the holder's pass: from
    /// <paramref name="before"/> early to one pass plus <paramref name="poll"/> (the step of the check's own polling loop) late.
    /// </summary>
    public static void Ends(double expected, double actual, string message, double before = 1.0 / 30.0 + 1e-6, double poll = 1.0 / 30.0)
    {
        var latest = expected + Lag + poll + 1e-6;
        if (actual < expected - before || actual > latest)
            throw new InvalidOperationException($"{message}: expected {expected} to {latest:0.###} (ended on the holder's pass), got {actual}");
    }
}

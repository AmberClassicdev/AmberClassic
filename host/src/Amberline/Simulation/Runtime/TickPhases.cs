using System.Diagnostics;

namespace Amberline.Simulation.Runtime;

/// <summary>
/// DIAGNOSTICS (Amber Classic, 20 December 2026; retail logs no server step times): the wall time of each phase of one server step, so a
/// "tick.slow" line and the "net.health" line say which phase was slow. A game on the VPS (dd20498a, 10afd85) fell up to 2.2 s behind the
/// wall clock in bursts of slow steps, and nothing in its log said where the time went. The marks cost a timestamp each and change nothing in
/// the game. One match runs per server process, so the counters are process-wide.
/// </summary>
public static class TickPhases
{
    public const int Bots = 0, HeroOrders = 1, HeroMovement = 2, UnitMovement = 3, Minions = 4, Neutral = 5, MapScript = 6, Shrines = 7,
        Combat = 8, Pets = 9, Shop = 10, Spells = 11, Buffs = 12, Items = 13, LateChampions = 14, BuffEnd = 15, Tooltips = 16,
        Respawns = 17, JungleWaves = 18, DeferredOrders = 19, Diagnostics = 20, Delivery = 21, Lifecycle = 22, Network = 23;

    public static readonly string[] Names =
    [
        "bots", "hero_orders", "hero_movement", "unit_movement", "minions", "neutral", "map_script", "shrines", "combat", "pets", "shop",
        "spells", "buffs", "items", "late_champions", "buff_end", "tooltips", "respawns", "jungle_waves", "deferred_orders", "diagnostics",
        "delivery", "lifecycle", "network",
    ];

    private static readonly double[] Step = new double[Names.Length];
    private static readonly double[] Window = new double[Names.Length];
    private static readonly double[] WindowMax = new double[Names.Length];
    private static long _mark;

    /// <summary>Starts timing from now (the next <see cref="Mark"/> measures from here).</summary>
    public static void Start() => _mark = Stopwatch.GetTimestamp();

    /// <summary>Adds the time since the last mark to <paramref name="phase"/> and restarts the clock.</summary>
    public static void Mark(int phase)
    {
        var now = Stopwatch.GetTimestamp();
        Step[phase] += Stopwatch.GetElapsedTime(_mark, now).TotalMilliseconds;
        _mark = now;
    }

    /// <summary>Clears the current step's times (before a server step).</summary>
    public static void BeginStep() => Array.Clear(Step);

    /// <summary>Adds the finished step to the window; returns its phases over 1 ms, slowest first, for a slow-step line.</summary>
    public static Dictionary<string, double> EndStep(bool describe)
    {
        for (var index = 0; index < Step.Length; index++)
        {
            Window[index] += Step[index];
            WindowMax[index] = Math.Max(WindowMax[index], Step[index]);
        }
        return describe ? Top(Step, 1.0) : [];
    }

    /// <summary>The window's total and largest single-step time per phase (over 1 ms in total), then clears the window.</summary>
    public static (Dictionary<string, double> Total, Dictionary<string, double> Max) TakeWindow()
    {
        var total = Top(Window, 1.0);
        var max = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var name in total.Keys) max[name] = Math.Round(WindowMax[Array.IndexOf(Names, name)], 1);
        Array.Clear(Window);
        Array.Clear(WindowMax);
        return (total, max);
    }

    private static Dictionary<string, double> Top(double[] values, double floor)
    {
        var result = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var index in Enumerable.Range(0, values.Length).Where(index => values[index] >= floor).OrderByDescending(index => values[index]))
            result[Names[index]] = Math.Round(values[index], 1);
        return result;
    }
}

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL. The bench's view of the team minds: with <c>AMBERLINE_BOT_TRACE</c> set to a file, each mind writes there what it reads of the
/// map and what it asks of each bot, every two seconds. Off (the default) it costs nothing; no decision reads it.
/// </summary>
internal static class BotTrace
{
    private static readonly StreamWriter? Out =
        Environment.GetEnvironmentVariable("AMBERLINE_BOT_TRACE") is { Length: > 0 } path ? new StreamWriter(path) { AutoFlush = true } : null;

    public static bool On => Out is not null;

    public static void Line(string line)
    {
        if (Out is null) return;
        lock (Out) Out.WriteLine(line);
    }
}

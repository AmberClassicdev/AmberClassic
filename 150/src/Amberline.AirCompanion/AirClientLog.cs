namespace Amberline.AirCompanion;

/// <summary>
/// DIAGNOSTICS (1.0.0.150 line, 20 December 2026): a copy of the AIR client's output (stdout and stderr: its traces and its uncaught errors,
/// "TypeError: Error #1009" and the like) in <c>&lt;stage&gt;\logs\air-&lt;UTC time&gt;.log</c>. The player app has no console, so without
/// it a client-side failure on a player's computer (a lobby click that does nothing) left no trace anywhere: the platform only sees the
/// calls the client sends. The newest <see cref="Kept"/> files are kept. Writing never throws: a log must not affect the client's life.
/// </summary>
internal sealed class AirClientLog : IDisposable
{
    internal const int Kept = 10;
    private readonly StreamWriter _writer;
    private readonly object _gate = new();
    private bool _broken;

    private AirClientLog(StreamWriter writer) => _writer = writer;

    /// <summary>The path of the open file, for the console line that names it.</summary>
    internal string? Path { get; private init; }

    /// <summary>Opens a new file under <paramref name="stageRoot"/>\logs, or returns null (no stage, or the file cannot be made).</summary>
    internal static AirClientLog? Open(string? stageRoot)
    {
        if (string.IsNullOrWhiteSpace(stageRoot)) return null;
        try
        {
            var logs = System.IO.Path.Combine(stageRoot, "logs");
            Directory.CreateDirectory(logs);
            Prune(logs);
            var stem = System.IO.Path.Combine(logs, $"air-{DateTime.UtcNow:yyyyMMdd-HHmmss}");
            for (var index = 0; index < 100; index++)
            {
                var path = stem + (index == 0 ? ".log" : $"-{index}.log");
                try
                {
                    var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
                    var log = new AirClientLog(new StreamWriter(stream) { AutoFlush = true }) { Path = path };
                    Console.WriteLine($"AIR client output is also written to {path}.");
                    return log;
                }
                catch (IOException) when (index < 99) { }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
        return null;
    }

    /// <summary>One line, with the UTC time of day it arrived.</summary>
    internal void Write(string prefix, string line)
    {
        lock (_gate)
        {
            if (_broken) return;
            try { _writer.WriteLine($"{DateTime.UtcNow:HH:mm:ss.fff} {prefix}{line}"); }
            catch (Exception exception) when (exception is IOException or ObjectDisposedException) { _broken = true; }
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _broken = true;
            try { _writer.Dispose(); }
            catch (IOException) { }
        }
    }

    /// <summary>Leaves room for the new file: deletes the oldest air-*.log files beyond <see cref="Kept"/> - 1.</summary>
    internal static void Prune(string logs)
    {
        foreach (var old in Directory.GetFiles(logs, "air-*.log").OrderByDescending(File.GetLastWriteTimeUtc).Skip(Kept - 1))
        {
            try { File.Delete(old); }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
        }
    }
}

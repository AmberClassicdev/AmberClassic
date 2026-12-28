using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Amberline.Data;

namespace Amberline.Simulation.Movement;

/// <summary>A failure of the helper process: it could not start, it exited, or it did not answer in time.</summary>
internal sealed class ExeHostException(string message) : Exception(message);

/// <summary>
/// NOT RETAIL (an addition retail never had: the retail server ran its own copy of this code): the x86 helper <c>native/exehost</c>, which
/// maps the player's own <c>League of Legends.exe</c> read-only after a SHA-256 check and runs the client's movement routines on request
/// over its stdin and stdout pipes (u32 op, u32 length, payload in; u32 length, payload out). One process serves one match.
/// </summary>
internal sealed class ExeHostProcess : IDisposable
{
    /// <summary>
    /// The executable of this line: <c>League of Legends.exe</c> 1.0.0.150 (9,725,800 bytes; the 1.0.0.132 line pins B2A1BF13...5E18). The
    /// helper (native/exehost/exehost.c) holds this executable's addresses and checks the same digest as it maps the file.
    /// </summary>
    internal const string GameExecutableSha256 = "0F830C6438F24270FDFAEA9702D20E6692FC7AFEE94BA048AD264A2C2E3BA1F0";

    // A frame takes well under a millisecond and the longest plan a few; a reply this late means the process hangs.
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(15);

    private readonly Process _process;
    private readonly Stream _in;
    private readonly Stream _out;
    private readonly Timer _watchdog;
    private byte[] _reply = new byte[1 << 16];
    private volatile bool _timedOut;

    /// <summary>The helper binary: <c>AMBERLINE_EXEHOST</c>, else <c>exehost.exe</c> beside the server, else the development build.</summary>
    internal static string? Locate()
    {
        var name = OperatingSystem.IsWindows() ? "exehost.exe" : "exehost";
        var configured = Environment.GetEnvironmentVariable("AMBERLINE_EXEHOST");
        if (!string.IsNullOrWhiteSpace(configured)) return configured;
        foreach (var candidate in new[]
                 {
                     Path.Combine(AppContext.BaseDirectory, name),
                     Path.Combine(Directory.GetCurrentDirectory(), "native", "exehost", "build", name),
                     Path.Combine(Directory.GetCurrentDirectory(), "emu", "native", "exehost", "build", name),
                 })
            if (File.Exists(candidate)) return candidate;
        return null;
    }

    /// <summary>Why the helper cannot run this match, or null when it can.</summary>
    internal static string? Unavailable(string? helper, string exe, string grid)
    {
        if (RuntimeInformation.OSArchitecture != Architecture.X64) return $"the host is {RuntimeInformation.OSArchitecture}; the helper needs x86-64";
        if (helper is null || !File.Exists(helper)) return "exehost is not installed beside the server";
        if (!File.Exists(exe)) return "League of Legends.exe is missing from the game data root";
        if (!IsTheGameExecutable(exe)) return "League of Legends.exe is not the 1.0.0.150 executable (SHA-256 differs)";
        if (!File.Exists(grid)) return "the map's navigation grid is missing";
        return null;
    }

    // The digest of an 8 MB file costs about 50 ms, and every match asks; a file is hashed again when its path, size or write time changes. The
    // helper checks the digest itself as it maps the file.
    private static readonly ConcurrentDictionary<(string Path, long Length, DateTime Written), bool> Hashed = new();

    private static bool IsTheGameExecutable(string exe)
    {
        var file = new FileInfo(exe);
        return Hashed.GetOrAdd((file.FullName, file.Length, file.LastWriteTimeUtc), _ =>
        {
            using var stream = file.OpenRead();
            return Convert.ToHexString(SHA256.HashData(stream)).Equals(GameExecutableSha256, StringComparison.Ordinal);
        });
    }

    /// <summary>Starts the helper on the match's grid with the client's collision settings and stamps the movement view's blocked cells (the turret stamps) into it.</summary>
    internal ExeHostProcess(string helper, string exe, string gridPath, NavigationGrid grid, IReadOnlyList<uint> collisionSettings)
    {
        var info = new ProcessStartInfo(helper)
        {
            UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            CreateNoWindow = true,
        };
        info.ArgumentList.Add(exe);
        info.ArgumentList.Add(gridPath);
        foreach (var bits in collisionSettings) info.ArgumentList.Add(bits.ToString("x8", CultureInfo.InvariantCulture));
        try { _process = Process.Start(info) ?? throw new ExeHostException("exehost did not start"); }
        catch (System.ComponentModel.Win32Exception failure) { throw new ExeHostException("exehost did not start: " + failure.Message); }
        _in = _process.StandardInput.BaseStream;
        _out = _process.StandardOutput.BaseStream;
        _watchdog = new Timer(_ => Kill(timedOut: true));
        try
        {
            var ready = Exchange(null, ReadOnlySpan<byte>.Empty, StartTimeout);
            var width = BitConverter.ToInt32(ready.Span[8..]);
            var height = BitConverter.ToInt32(ready.Span[12..]);
            if (width != grid.CountX || height != grid.CountY)
                throw new ExeHostException($"exehost loaded a {width}x{height} grid, the server a {grid.CountX}x{grid.CountY} one");
            // An exehost of an earlier build ignores the settings and answers without this word. It still moves the units (on the executable's
            // fallbacks), which is far closer to the client than the server's own mover: the match goes on and its log says 0.
            CollisionSettingsTaken = ready.Length >= 20 ? BitConverter.ToInt32(ready.Span[16..]) : 0;
            var stamped = Call(2, grid.WalkableMovement.Span);
            if (BitConverter.ToUInt32(stamped.Span[4..]) != 0)
                throw new ExeHostException("the movement view does not block a cell the grid file blocks");
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    internal int ProcessId => _process.Id;

    /// <summary>How many of the client's collision settings the helper stored: 12, or 0 when it runs on the executable's fallbacks.</summary>
    internal int CollisionSettingsTaken { get; }

    /// <summary>
    /// The [Collision] settings as the 1.0.0.150 client's loader (0x8f3ea0) leaves them in its memory, as 32-bit words in the loader's order: the
    /// value of <c>DATA/CFG/defaults/NSEAI.cfg</c>, else the loader's fallback. Read in the running client (28 December 2026): the cells
    /// hold the shipped file's values. Empty without the file; the executable then keeps its fallbacks, as the client would.
    /// </summary>
    internal static IReadOnlyList<uint> CollisionSettings(string path)
    {
        if (!File.Exists(path)) return [];
        var file = ClientTextConfig.Load(path);
        uint Real(string key, float fallback) => BitConverter.SingleToUInt32Bits((float)file.Float("Collision", key, fallback));
        // The loader hands its fallback over in milliseconds and stores the answer times 0.001f.
        uint Seconds(string key, float fallback) => BitConverter.SingleToUInt32Bits((float)file.Float("Collision", key, fallback * 1000f) * 0.001f);
        uint Whole(string key, int fallback) => unchecked((uint)(int)file.Float("Collision", key, fallback));
        return
        [
            Real("MinSpeedRatioBeforeStuck", 0.2f), Real("ExtraSeparationSpeed", 0.1f), Seconds("StuckDelayInMS", 0.05f),
            Whole("CanActorsSlideIntoOccupiedGridSquares", 1), Whole("CanActorsPathDiagonallyBetweenOccupiedSquares", 0),
            Real("MinionMaxCollisionAvoidanceRatio", 1.5f), Real("MinCollisionAvoidanceDist", 500f), Real("MaxCollisionAvoidanceDist", 2000f),
            Seconds("TimeBetweenRepathsInMS", 0.25f), Real("AvoidanceRadiusIncrease", 100f), Real("MaxAvoidanceRadiusCost", 100f),
            Real("MaxAvoidanceRadiusFixedCost", 50f),
        ];
    }

    /// <summary>One request and its reply. The reply is valid until the next call.</summary>
    internal ReadOnlyMemory<byte> Call(uint op, ReadOnlySpan<byte> payload)
    {
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        try { return Exchange(op, payload, CallTimeout); }
        finally { ExeHostTiming.Add(System.Diagnostics.Stopwatch.GetTimestamp() - started); }
    }

    private ReadOnlyMemory<byte> Exchange(uint? op, ReadOnlySpan<byte> payload, TimeSpan timeout)
    {
        _watchdog.Change(timeout, Timeout.InfiniteTimeSpan);
        try
        {
            if (op is { } code)
            {
                Span<byte> head = stackalloc byte[8];
                BitConverter.TryWriteBytes(head, code);
                BitConverter.TryWriteBytes(head[4..], payload.Length);
                _in.Write(head);
                _in.Write(payload);
                _in.Flush();
            }
            Span<byte> length = stackalloc byte[4];
            _out.ReadExactly(length);
            var n = BitConverter.ToInt32(length);
            if (n < 0) throw new IOException("bad reply length");
            if (_reply.Length < n) _reply = new byte[Math.Max(n, _reply.Length * 2)];
            _out.ReadExactly(_reply, 0, n);
            return _reply.AsMemory(0, n);
        }
        catch (Exception failure) when (failure is IOException or EndOfStreamException or ObjectDisposedException or InvalidOperationException)
        {
            throw new ExeHostException(Describe(failure));
        }
        finally
        {
            _watchdog.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }
    }

    private string Describe(Exception failure)
    {
        if (_timedOut) return $"exehost did not answer within {CallTimeout.TotalSeconds:0} s";
        try
        {
            if (_process.WaitForExit(2000))
            {
                var error = _process.StandardError.ReadToEnd().Trim();
                return $"exehost stopped (exit 0x{_process.ExitCode:x}){(error.Length > 0 ? ": " + error : "")}";
            }
        }
        catch (InvalidOperationException) { }
        return "exehost pipe failed: " + failure.Message;
    }

    /// <summary>DIAGNOSTICS: ends the process as a crash would (the restart checks).</summary>
    internal void Kill(bool timedOut = false)
    {
        _timedOut |= timedOut;
        try { _process.Kill(); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
    }

    public void Dispose()
    {
        _watchdog?.Dispose();
        // End of input makes the helper exit by itself (exehost.c ReadExact); a helper that does not is ended.
        try { _in?.Dispose(); } catch (IOException) { }
        try { if (!_process.WaitForExit(1000)) _process.Kill(); } catch (InvalidOperationException) { }
        _process.Dispose();
    }
}

/// <summary>
/// DIAGNOSTICS (owner playtest diagnostic, not retail): the wall time spent waiting on the exehost helper (requests and replies), for the
/// server's <c>server.health</c> line. One server process runs one match, so process-wide counters are that match's.
/// </summary>
public static class ExeHostTiming
{
    private static long _ticks;
    private static long _calls;

    internal static void Add(long elapsedTicks)
    {
        Interlocked.Add(ref _ticks, elapsedTicks);
        Interlocked.Increment(ref _calls);
    }

    /// <summary>Total milliseconds spent in exehost calls since the process started.</summary>
    public static double Milliseconds => Interlocked.Read(ref _ticks) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;

    /// <summary>Exehost calls since the process started.</summary>
    public static long Calls => Interlocked.Read(ref _calls);
}

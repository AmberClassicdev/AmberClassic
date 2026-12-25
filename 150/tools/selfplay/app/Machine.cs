// The machine: processor load, memory, and keeping it awake while the program's games run.
using System.Globalization;
using System.Runtime.InteropServices;

namespace PartiesRobots;

public sealed class Machine
{
    private (double Total, double Idle)? _before;

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus { public uint Length, Load; public ulong TotalPhys, AvailPhys, TotalPage, AvailPage, TotalVirtual, AvailVirtual, AvailExtended; }
    [DllImport("kernel32.dll")] private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
    [DllImport("kernel32.dll")] private static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DllImport("kernel32.dll")] private static extern uint SetThreadExecutionState(uint flags);

    public static (double TotalGB, double FreeGB) Memory()
    {
        if (OperatingSystem.IsWindows())
        {
            var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
            GlobalMemoryStatusEx(ref status);
            return (status.TotalPhys / (double)(1L << 30), status.AvailPhys / (double)(1L << 30));
        }
        var values = File.ReadLines("/proc/meminfo").Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToDictionary(p => p[0].TrimEnd(':'), p => double.Parse(p[1], CultureInfo.InvariantCulture));
        return (values["MemTotal"] / (1 << 20), values["MemAvailable"] / (1 << 20));
    }

    /// <summary>Load in percent since the last call; null on the first.</summary>
    public double? Processor()
    {
        double total, idle;
        if (OperatingSystem.IsWindows())
        {
            GetSystemTimes(out var i, out var kernel, out var user);
            (total, idle) = (kernel + user, i);   // kernel time holds the idle time
        }
        else
        {
            var ticks = File.ReadLines("/proc/stat").First().Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1).Take(8).Select(v => double.Parse(v, CultureInfo.InvariantCulture)).ToArray();
            (total, idle) = (ticks.Sum(), ticks[3] + ticks[4]);
        }
        var before = _before;
        _before = (total, idle);
        return before is { } b && total > b.Total ? 100.0 * (1.0 - (idle - b.Idle) / (total - b.Total)) : null;
    }

    private static System.Diagnostics.Process? _awake;

    /// <summary>Nothing is changed in the system's settings. On Linux systemd-inhibit asks for it, and ends with this program, however it ends.</summary>
    public static void KeepAwake(bool on)
    {
        if (OperatingSystem.IsWindows()) { SetThreadExecutionState(on ? 0x80000001 : 0x80000000); return; }
        if (_awake is { HasExited: false } old) old.Kill(true);
        _awake = null;
        if (!on) return;
        try
        {
            _awake = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("systemd-inhibit")
            {
                ArgumentList = { "--what=idle:sleep", "--who=Parties de robots", "--why=Parties en cours", "tail", $"--pid={Environment.ProcessId}", "-f", "/dev/null" },
                UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
            });
        }
        catch (System.ComponentModel.Win32Exception) { }   // a system without it: the machine follows its own settings
    }

    /// <summary>A game takes under 1 GB; 4 GB are left to the system and a quarter of the threads (2 at least).</summary>
    public static int DefaultJobs(int set)
    {
        var cores = Environment.ProcessorCount;
        return set > 0 ? Math.Min(cores, set) : Math.Max(1, Math.Min(cores - Math.Max(2, cores / 4), (int)Math.Floor(Memory().TotalGB - 4)));
    }
}

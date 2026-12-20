using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (1.0.0.150 line, owner's ask of 20 December 2026: a new player gets the game and every missing file it needs, nothing to unzip): the two
/// Windows runtimes the stock game needs and does not carry in its own folder. <c>League of Legends.exe</c> 1.0.0.150 imports <c>d3dx9_39.dll</c>
/// (DirectX End-User Runtime, June 2010) and binds <c>MSVCR80.dll</c>/<c>MSVCP80.dll</c> through its manifest (<c>Microsoft.VC80.CRT</c>
/// 8.0.50727.762, x86): read from the exe's import table and embedded manifest. Neither is in the game folder, the client bundle or a fresh
/// Windows 10/11; without them the game does not start. Retail's installer ran Microsoft's redistributables; so does this, with Microsoft's own
/// packages from download.microsoft.com, pinned by size and SHA-256 (downloaded and hashed on 20 December 2026), each run by Windows' elevation
/// prompt (Microsoft is the publisher it shows). Only what is missing is fetched and run. Never stops an install or a start: what is still
/// missing afterwards comes back as one sentence for the player, and the next start tries again.
/// </summary>
internal static class GameRuntimes
{
    internal sealed record Package(string Name, string Url, string FileName, long Size, string Sha256);

    /// <summary>The DirectX End-User Runtimes (June 2010), an IExpress package of DXSETUP and its cabinets; <c>d3dx9_39.dll</c> is among them.</summary>
    internal static readonly Package DirectX = new("DirectX End-User Runtime (June 2010)",
        "https://download.microsoft.com/download/8/4/A/84A35BF1-DAFE-4AE8-82AF-AD2AE20B6B14/directx_Jun2010_redist.exe", "directx_Jun2010_redist.exe",
        100_275_120, "053F76DCBB28802E23341B6A787E3B0791C0FA5C8D4D011B1044172DBF89C73B");

    /// <summary>
    /// The Visual C++ 2005 SP1 redistributable, x86, with Microsoft's MFC security update (8.0.50727.6195); its publisher policy sends the game's
    /// 8.0.50727.762 to it.
    /// </summary>
    internal static readonly Package VisualC = new("Microsoft Visual C++ 2005 Redistributable (x86)",
        "https://download.microsoft.com/download/8/B/4/8B42259F-5D70-43F4-AC2E-4B208FD8D66A/vcredist_x86.EXE", "vcredist_x86.exe",
        2_710_520, "8648C5FC29C44B9112FE52F9A33F80E7FC42D10F3B5B42B2121542A13E44ADFD");

    private const string Vc80Prefix = "x86_microsoft.vc80.crt_1fc8b3b9a1e18e3b_";
    private static readonly Version Vc80Wanted = new(8, 0, 50727, 762);
    private const int ElevationCancelled = 1223, ElevationRequired = 740;

    /// <summary>Whether a folder holds <c>d3dx9_39.dll</c>: the 32-bit system folder, or the game's own folder.</summary>
    internal static bool HasD3dx9(string folder) => File.Exists(Path.Combine(folder, "d3dx9_39.dll"));

    /// <summary>
    /// Whether Windows' side-by-side store holds the x86 VC80 CRT at 8.0.50727.762 or later with its two DLLs (a later one comes with the policy that
    /// redirects 762 to it), or the game's folder holds a private <c>Microsoft.VC80.CRT</c> assembly.
    /// </summary>
    internal static bool HasVc80(string windows, string? game = null)
    {
        if (game is not null && File.Exists(Path.Combine(game, "Microsoft.VC80.CRT", "Microsoft.VC80.CRT.manifest"))) return true;
        try
        {
            foreach (var folder in Directory.EnumerateDirectories(Path.Combine(windows, "WinSxS"), Vc80Prefix + "*"))
            {
                var rest = Path.GetFileName(folder)[Vc80Prefix.Length..];
                var end = rest.IndexOf('_');
                if (Version.TryParse(end < 0 ? rest : rest[..end], out var version) && version.Major == 8 && version >= Vc80Wanted &&
                    File.Exists(Path.Combine(folder, "msvcr80.dll")) && File.Exists(Path.Combine(folder, "msvcp80.dll")))
                    return true;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
        return false;
    }

    /// <summary>The packages this PC still needs for the game in <paramref name="game"/>; none off Windows (Wine has its own, linux.sh).</summary>
    internal static IReadOnlyList<Package> Missing(string? game)
    {
        if (!OperatingSystem.IsWindows()) return [];
        var missing = new List<Package>();
        var systemX86 = Environment.GetFolderPath(Environment.SpecialFolder.SystemX86);
        if (!HasD3dx9(systemX86) && !(game is not null && HasD3dx9(game))) missing.Add(DirectX);
        if (!HasVc80(Environment.GetFolderPath(Environment.SpecialFolder.Windows), game)) missing.Add(VisualC);
        return missing;
    }

    /// <summary>
    /// Fetches and runs what is missing. Returns the log's words and, when something is still missing afterwards, the sentence for the player
    /// (else null). <paramref name="progress"/> gets each step; <paramref name="cancel"/> stops a download.
    /// </summary>
    internal static (string Log, string? Problem) Ensure(string? game, IProgress<InstallProgress>? progress = null, CancellationToken cancel = default)
    {
        var missing = Missing(game);
        if (missing.Count == 0) return ("present", null);
        var folder = Path.Combine(Path.GetTempPath(), "Amberline 150 runtimes");
        var log = new List<string>();
        foreach (var package in missing)
        {
            try
            {
                var file = Fetch(package, folder, progress, cancel);
                progress?.Report(new($"Installing {package.Name}… Windows asks for your permission."));
                log.Add($"{package.FileName}: {(package == DirectX ? RunDirectX(file, folder) : Run(file, "/Q", elevate: true))}");
            }
            catch (OperationCanceledException) when (cancel.IsCancellationRequested) { throw; }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or HttpRequestException or Win32Exception or
                InvalidDataException or OperationCanceledException)
            {
                log.Add($"{package.FileName}: {exception.Message}");
            }
        }
        var still = Missing(game);
        if (still.Count == 0)
        {
            try { Directory.Delete(folder, recursive: true); }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
            return ("installed (" + string.Join("; ", log) + ")", null);
        }
        return ("still missing: " + string.Join(", ", still.Select(package => package.FileName)) + " (" + string.Join("; ", log) + ")",
            "The game may not start on this PC: Windows still lacks " + string.Join(" and ", still.Select(package => package.Name)) +
            ". Amberline tries again at the next start; you can also install it yourself from Microsoft: " +
            string.Join(" ", still.Select(package => package.Url)));
    }

    /// <summary>The package in <paramref name="folder"/>, downloaded unless a copy with the pinned size and SHA-256 is already there.</summary>
    private static string Fetch(Package package, string folder, IProgress<InstallProgress>? progress, CancellationToken cancel)
    {
        Directory.CreateDirectory(folder);
        var target = Path.Combine(folder, package.FileName);
        if (Matches(target, package)) return target;
        var partial = target + ".part";
        progress?.Report(new($"Downloading {package.Name} from Microsoft…", 0));
        using (var client = new HttpClient { Timeout = TimeSpan.FromMinutes(30) })
        using (var response = client.Send(new HttpRequestMessage(HttpMethod.Get, package.Url), HttpCompletionOption.ResponseHeadersRead, cancel))
        {
            response.EnsureSuccessStatusCode();
            using var body = response.Content.ReadAsStream(cancel);
            using var output = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None);
            var buffer = new byte[1 << 20];
            long done = 0;
            int read, shown = -1;
            while ((read = body.Read(buffer)) > 0)
            {
                cancel.ThrowIfCancellationRequested();
                output.Write(buffer, 0, read);
                done += read;
                if (done > package.Size) throw new InvalidDataException($"Microsoft's answer is larger than {package.FileName}.");
                var percent = (int)(done * 100 / package.Size);
                if (percent != shown) progress?.Report(new($"Downloading {package.Name} from Microsoft…", shown = percent));
            }
        }
        File.Move(partial, target, overwrite: true);
        if (!Matches(target, package))
        {
            File.Delete(target);
            throw new InvalidDataException($"{package.FileName} from Microsoft is not the expected file (size or SHA-256 differs), so it was not run.");
        }
        return target;
    }

    private static bool Matches(string path, Package package)
    {
        if (!File.Exists(path) || new FileInfo(path).Length != package.Size) return false;
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)) == package.Sha256;
    }

    /// <summary>The DirectX package unpacks itself (IExpress <c>/Q /C /T:</c>), then its DXSETUP installs quietly.</summary>
    private static string RunDirectX(string package, string folder)
    {
        var unpacked = Path.Combine(folder, "directx");
        if (Directory.Exists(unpacked)) Directory.Delete(unpacked, recursive: true);
        Directory.CreateDirectory(unpacked);
        var unpack = Run(package, $"/Q /C /T:\"{unpacked}\"", elevate: false);
        var setup = Path.Combine(unpacked, "DXSETUP.exe");
        if (!File.Exists(setup)) return $"unpack {unpack}, no DXSETUP.exe";
        return $"unpack {unpack}, setup {Run(setup, "/silent", elevate: true)}";
    }

    /// <summary>
    /// Runs a Microsoft package and waits for it: elevated through Windows' prompt, or as the player first and elevated only when Windows says it must
    /// be. Returns its exit code in words; a refused prompt is said so.
    /// </summary>
    private static string Run(string file, string arguments, bool elevate)
    {
        var start = new ProcessStartInfo(file, arguments) { UseShellExecute = elevate, WorkingDirectory = Path.GetDirectoryName(file)! };
        if (elevate) start.Verb = "runas";
        Process? process;
        try { process = Process.Start(start); }
        catch (Win32Exception exception) when (exception.NativeErrorCode == ElevationCancelled) { return "the permission prompt was refused"; }
        catch (Win32Exception exception) when (!elevate && exception.NativeErrorCode == ElevationRequired) { return Run(file, arguments, elevate: true); }
        if (process is null) return "did not start";
        using (process)
        {
            process.WaitForExit();
            return "exit " + process.ExitCode.ToString(CultureInfo.InvariantCulture);
        }
    }
}

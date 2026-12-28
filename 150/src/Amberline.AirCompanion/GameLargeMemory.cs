using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (owner's ask of 28 December 2026: 4 GB for the game instead of 2 GB). Windows gives a 32-bit program 4 GB of addresses only when its
/// file carries the "large address aware" flag, which the 1.0.0.150 game lacks; it is read as the process is made, so it cannot be set in memory
/// afterwards. <c>League of Legends.exe</c> stays Riot's, byte for byte (setup, the host and exehost check its SHA-256): the game is started from a
/// copy beside it, <see cref="CopyName"/>, which differs by that one bit.
/// <para>Riot's own file is started whenever anything is in the way: another executable, a copy that cannot be written or started, or a copy that
/// ended within <see cref="EarlyEnd"/> of an earlier start (<see cref="OffFile"/> beside it says so; deleting that file tries again). Under Wine
/// nothing is copied: the player kit's Proton already gives every 32-bit program 4 GB.</para>
/// </summary>
internal static class GameLargeMemory
{
    internal const string CopyName = "League of Legends 4GB.exe";

    /// <summary>Written beside the copy when it is not to be used again on this PC.</summary>
    internal const string OffFile = "amberline-4gb-off.txt";

    /// <summary>Where the flag's byte lies in the 1.0.0.150 executable (the COFF header's Characteristics), and its two values.</summary>
    internal const int FlagOffset = 0x13E;
    internal const byte Stock = 0x02, Large = 0x22;

    /// <summary>SHA-256 of the 1.0.0.150 executable with that one byte changed.</summary>
    internal const string CopySha256 = "A5A44C9E921035EFC1EF7EA437B0E3A7CDF3C9787D6A95ADDFEC2CA9DF0CB33D";

    /// <summary>A game that ends sooner than this after its start never got as far as its loading screen's end.</summary>
    internal static readonly TimeSpan EarlyEnd = TimeSpan.FromSeconds(10);

    /// <summary>Starts the game from the copy, or from <paramref name="start"/>'s own executable when the copy cannot be used.</summary>
    internal static Process? Start(ProcessStartInfo start, Action<string> log)
    {
        var stock = start.FileName;
        var (executable, words) = !OperatingSystem.IsWindows() ? (stock, "Riot's file (not Windows)")
            : UnderWine() ? (stock, "Riot's file (Wine sets the limit)") : Choose(stock);
        log("game memory: " + words);
        return Start(start, executable, log, Process.Start);
    }

    /// <summary>The start itself, for <see cref="Start(ProcessStartInfo, Action{string})"/> and its check.</summary>
    internal static Process? Start(ProcessStartInfo start, string executable, Action<string> log, Func<ProcessStartInfo, Process?> run)
    {
        var stock = start.FileName;
        if (executable == stock) return run(start);
        start.FileName = executable;
        try
        {
            if (run(start) is { } game)
            {
                _ = WatchAsync(game.Id, Path.GetDirectoryName(stock)!, log);
                return game;
            }
            log("game memory: the 4 GB copy did not start; Riot's file is used");
        }
        catch (Exception exception) when (exception is Win32Exception or IOException or UnauthorizedAccessException)
        { log($"game memory: the 4 GB copy could not be started ({exception.Message}); Riot's file is used"); }
        start.FileName = stock;
        return run(start);
    }

    /// <summary>The file to start for <paramref name="stock"/>: the copy, made or made again when it is missing or not exactly ours, or itself.</summary>
    internal static (string Executable, string Words) Choose(string stock, string stockSha256 = RetailClients.GameExecutableSha256, string copySha256 = CopySha256)
    {
        var folder = Path.GetDirectoryName(stock)!;
        var copy = Path.Combine(folder, CopyName);
        var part = copy + ".part";
        try
        {
            if (File.Exists(Path.Combine(folder, OffFile))) return (stock, $"Riot's file (2 GB): {OffFile} is there");
            if (File.Exists(copy) && RetailClients.Sha256(copy) == copySha256) return (copy, "4 GB copy");
            var bytes = File.ReadAllBytes(stock);
            if (Sha(bytes) != stockSha256 || bytes[FlagOffset] != Stock) return (stock, "Riot's file (2 GB): not the 1.0.0.150 executable");
            bytes[FlagOffset] = Large;
            if (Sha(bytes) != copySha256) return (stock, "Riot's file (2 GB): the copy is not the expected one");
            File.WriteAllBytes(part, bytes);
            File.Move(part, copy, overwrite: true);
            // Read again: a file that something on this PC took away or changed as it was written is not started.
            return RetailClients.Sha256(copy) == copySha256 ? (copy, "4 GB copy made") : (stock, "Riot's file (2 GB): the copy did not stay as written");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        { return (stock, $"Riot's file (2 GB): the copy could not be made ({exception.Message})"); }
        finally
        {
            try { File.Delete(part); }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
        }
    }

    /// <summary>Turns the copy off for the next starts when this one ends at once: a player whose PC refuses it plays at the second try.</summary>
    private static async Task WatchAsync(int id, string folder, Action<string> log)
    {
        try
        {
            using var limit = new CancellationTokenSource(EarlyEnd);
            try
            {
                using var game = Process.GetProcessById(id);
                await game.WaitForExitAsync(limit.Token).ConfigureAwait(false);
            }
            catch (ArgumentException) { }   // it has already ended
            TurnOff(folder);
            log($"game memory: the 4 GB copy ended within {EarlyEnd.TotalSeconds:0} s; the next start uses Riot's file");
        }
        catch (OperationCanceledException) { }   // it runs
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
        { log($"game memory: the 4 GB copy is not watched ({exception.Message})"); }
    }

    internal static void TurnOff(string folder) =>
        File.WriteAllText(Path.Combine(folder, OffFile), "The 4 GB copy of the game ended right after its start, so the original file is used. Delete this file to try the copy again.\r\n");

    private static bool UnderWine() =>
        NativeLibrary.TryLoad("ntdll.dll", out var ntdll) && NativeLibrary.TryGetExport(ntdll, "wine_get_version", out _);

    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
}

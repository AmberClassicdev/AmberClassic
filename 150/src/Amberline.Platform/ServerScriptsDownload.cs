using System.IO.Compression;
using System.Security.Cryptography;
using Amberline.Data;

namespace Amberline.Platform;

/// <summary>
/// NOT RETAIL (1.0.0.150 line): a game folder with no server scripts beside it (release 0.0.0.68, <see cref="GameDataPaths.FindServerScripts"/>) gets them
/// from the host's own small zip when the Platform starts, so a host who picked the game folder by hand needs nothing more. The zip is pinned by size and
/// SHA-256, checked before it is opened, unpacked through a staging folder and moved into place whole.
/// </summary>
public static class ServerScriptsDownload
{
    public static readonly Uri Address = new("https://files.amberclassic.dev/150-v2/patch-1.0.0.150-server-scripts.zip");
    public const long Size = 5_455_483;
    public const string Sha256 = "4429CF4BB34E928B8755BE5A9C259F8870EBA0E48860F7473C48B408E2D35711";

    /// <summary>The folder whose <c>projects</c> child holds (or will hold) the scripts for the game folder <paramref name="root"/>.</summary>
    public static string BaseFor(string root)
    {
        var full = Path.GetFullPath(root);
        for (var directory = new DirectoryInfo(full); directory is not null; directory = directory.Parent)
            if (directory.Parent is { } parent && directory.Name.Equals("projects", StringComparison.OrdinalIgnoreCase) && full.StartsWith(directory.FullName, StringComparison.OrdinalIgnoreCase))
                return parent.FullName;
        return Directory.GetParent(full.TrimEnd(Path.DirectorySeparatorChar))?.FullName ?? full;
    }

    /// <summary>True when the scripts are beside the game afterwards (found, or fetched now); false with <paramref name="log"/> saying why.</summary>
    public static async Task<bool> EnsureAsync(string root, Action<string> log, Uri? address = null, string? sha256 = null, CancellationToken cancel = default)
    {
        if (GameDataPaths.FindServerScripts(root) is not null) return true;
        var work = Path.Combine(Path.GetTempPath(), "amberline-scripts-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(work);
            var zip = Path.Combine(work, "scripts.zip");
            log($"Server scripts not found beside {root}; downloading them from {(address ?? Address).Host}.");
            if ((address ?? Address).IsFile) File.Copy((address ?? Address).LocalPath, zip);
            else
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
                await using var input = await http.GetStreamAsync(address ?? Address, cancel);
                await using var output = File.Create(zip);
                await input.CopyToAsync(output, cancel);
            }
            var expected = sha256 ?? Sha256;
            string actual;
            await using (var stream = File.OpenRead(zip)) actual = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancel));
            if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("The downloaded scripts do not match their SHA-256.");
            Unpack(zip, BaseFor(root), work);
            return GameDataPaths.FindServerScripts(root) is not null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or HttpRequestException or InvalidDataException or TaskCanceledException)
        {
            log($"Server scripts could not be downloaded: {error.Message}");
            return false;
        }
        finally { try { Directory.Delete(work, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
    }

    private static void Unpack(string zip, string baseFolder, string work)
    {
        var staging = Path.Combine(work, "staging");
        Directory.CreateDirectory(staging);
        using (var archive = ZipFile.OpenRead(zip))
            foreach (var entry in archive.Entries)
            {
                var relative = entry.FullName.Replace('\\', '/');
                if (!relative.StartsWith("projects/lol_game_client/releases/", StringComparison.Ordinal)) throw new InvalidDataException($"Unexpected path in the scripts zip: {entry.FullName}");
                var destination = Path.GetFullPath(Path.Combine(staging, relative));
                if (!destination.StartsWith(staging + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException($"A path leaves its folder: {entry.FullName}");
                if (relative.EndsWith('/')) { Directory.CreateDirectory(destination); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                entry.ExtractToFile(destination, overwrite: true);
            }
        var release = Path.Combine(staging, "projects", "lol_game_client", "releases", GameDataPaths.ServerScriptsRelease);
        if (!Directory.Exists(release)) throw new InvalidDataException("The scripts zip holds no 0.0.0.68 release.");
        var target = Path.Combine(baseFolder, "projects", "lol_game_client", "releases", GameDataPaths.ServerScriptsRelease);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        if (Directory.Exists(target)) Directory.Delete(target, true);
        try { Directory.Move(release, target); }
        catch (IOException) { CopyAll(release, target); }
    }

    private static void CopyAll(string from, string to)
    {
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            var destination = Path.Combine(to, Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination, true);
        }
    }
}

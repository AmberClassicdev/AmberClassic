using System.IO.Compression;

// Linked as source into the Platform as well (see RetailClients.cs): the host's games read the same two folders as the players' client.
#if AMBERLINE_HOST_FOLDERS
namespace Amberline.Platform.Folders;
#else
namespace Amberline.AirCompanion;
#endif

/// <summary>
/// NOT RETAIL (Amber Classic, owner's request of 22 December 2026): Summoner's Rift in autumn (LEVELS/Map2) and in winter (LEVELS/Map6), which the
/// 1.0.0.150 client does not ship. They come as one small zip from the bundle's host, pinned by size and SHA-256, and are unpacked into the game's LEVELS
/// folder. 150/tools/maps/build_rift_pack.py makes the zip: 1.0.0.132's two folders with the 1.0.0.150 rule files of LEVELS/Map1 (scripts, constants,
/// items, experience), so both play as the client's own Summoner's Rift, and with the scene files mended
/// that the 1.0.0.150 client draws wrongly. Each folder carries <see cref="Marker"/> with the pack's <see cref="Version"/>: a folder without it, or with
/// an older one, is not this pack's and is replaced.
/// </summary>
internal static class RiftScenePack
{
    internal static readonly Uri Address = new("https://files.amberclassic.dev/150-v2/patch-1.0.0.150-autumn-winter-2.zip");
    internal const long Size = 150_200_597;
    internal const string Sha256 = "354688C2D0C85E63284ACF578B525B4A5626A30E5CE6137AED73DDF4D5B9D6D1";
    internal const long Unpacked = 268_343_567;

    /// <summary>
    /// The pack's version, the text of each folder's marker file. A pack whose files change gets the next one, with its new pin and file name (the older
    /// zip stays on the host for the versions that ask for it). 2: Autumn's water and cart wheels, Winter's nutcrackers, gifts and hats.
    /// </summary>
    internal const string Version = "2";
    internal const string Marker = "amber-rift.txt";
    internal static readonly string[] Maps = ["Map2", "Map6"];

    internal static bool Installed(string game) => Maps.All(map => InstalledMap(game, map));

    internal static bool InstalledMap(string game, string map)
    {
        try
        {
            var marker = Path.Combine(game, "LEVELS", map, Marker);
            return File.Exists(marker) && File.ReadAllText(marker).Trim() == Version;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>
    /// Unpacks the zip (entries <c>LEVELS/Map2/…</c> and <c>LEVELS/Map6/…</c> only) into <paramref name="game"/>: into a staging folder first, then each
    /// map is moved into place whole, so a stop leaves no half map that would pass for one. A map folder that is there without this pack's marker is
    /// somebody's own: it is kept beside the game's LEVELS, as <c>LEVELS-before-amber\MapN</c>.
    /// </summary>
    internal static void Unpack(string zip, string game, CancellationToken cancel = default)
    {
        var levels = Path.Combine(game, "LEVELS");
        if (!Directory.Exists(levels)) throw new InvalidDataException($"No LEVELS folder in {game}");
        var staging = Path.Combine(game, ".amber-maps-staging");
        if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
        Directory.CreateDirectory(staging);
        // The zip gives every file of every pack the same date. The host's file share keeps a file's SHA-256 while its size and last write time are
        // unchanged (HostFileShare.Build), so a file replaced by one of the same size must carry a new time, or players get the older pack's hash.
        var now = DateTime.UtcNow;
        try
        {
            using (var archive = ZipFile.OpenRead(zip))
                foreach (var entry in archive.Entries)
                {
                    cancel.ThrowIfCancellationRequested();
                    var relative = entry.FullName.Replace('\\', '/');
                    if (!Maps.Any(map => relative.StartsWith($"LEVELS/{map}/", StringComparison.Ordinal)))
                        throw new InvalidDataException($"The map pack holds an unexpected path: {entry.FullName}");
                    var destination = Path.GetFullPath(Path.Combine(staging, relative["LEVELS/".Length..]));
                    if (!destination.StartsWith(Path.GetFullPath(staging) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException($"The map pack holds a path that leaves its folder: {entry.FullName}");
                    if (relative.EndsWith('/')) { Directory.CreateDirectory(destination); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                    entry.ExtractToFile(destination, overwrite: true);
                    File.SetLastWriteTimeUtc(destination, now);
                }
            foreach (var map in Maps)
                if (!File.Exists(Path.Combine(staging, map, Marker))) throw new InvalidDataException($"The map pack holds no whole {map}");
            foreach (var map in Maps)
            {
                var final = Path.Combine(levels, map);
                if (Directory.Exists(final))
                {
                    if (File.Exists(Path.Combine(final, Marker))) Directory.Delete(final, recursive: true);
                    else
                    {
                        var kept = Path.Combine(game, "LEVELS-before-amber", map);
                        for (var i = 2; Directory.Exists(kept); i++) kept = Path.Combine(game, "LEVELS-before-amber", $"{map}-{i}");
                        Directory.CreateDirectory(Path.GetDirectoryName(kept)!);
                        Directory.Move(final, kept);
                    }
                }
                Directory.Move(Path.Combine(staging, map), final);
            }
        }
        finally { if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true); }
    }

#if !AMBERLINE_HOST_FOLDERS
    /// <summary>The player's download window (<see cref="PlayerInstallWindow.FetchRiftScenes"/>), set for the starts a person opens; null elsewhere.</summary>
    internal static Func<string, bool>? Fetch { get; set; }

    /// <summary>
    /// A player's start, before AIR opens: fetches the two maps when the game does not have them. A failure or a Cancel is logged and the start goes on;
    /// the next start asks again. Until then a custom game on Autumn or Winter cannot load on this PC.
    /// </summary>
    internal static void Ensure(string game, Action<string>? write = null)
    {
        write ??= Console.WriteLine;
        if (Installed(game)) { write("autumn and winter maps: on this PC"); return; }
        if (Fetch is null) { write("autumn and winter maps: not on this PC"); return; }
        write("autumn and winter maps: " + (Fetch(game) ? "downloaded" : "not downloaded; games on them cannot load on this PC until the next start fetches them"));
    }

    /// <summary>Fetches and unpacks the pack for <paramref name="game"/>; false (and nothing half-done kept) when it cannot.</summary>
    internal static async Task<bool> EnsureAsync(string game, string work, IProgress<InstallProgress>? progress, CancellationToken cancel, Action<string> log,
        ClientBundleDownload.Source? pinned = null)
    {
        var source = pinned ?? new ClientBundleDownload.Source(Address, Size, Sha256, Unpacked, "the Autumn and Winter maps");
        var target = Path.Combine(work, Path.GetFileName(source.Address.AbsolutePath));
        try
        {
            using var http = ClientBundleDownload.Client();
            if (!ClientBundleDownload.Room(source, target, out var why)) { log($"map pack: {why}"); return false; }
            await ClientBundleDownload.DownloadAsync(http, source, target, progress, cancel);
            progress?.Report(new("Unpacking the Autumn and Winter maps…"));
            await Task.Run(() => Unpack(target, game, cancel), cancel);
            log($"map pack: installed into {game}");
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or HttpRequestException or InvalidDataException or OperationCanceledException)
        {
            log($"map pack: not installed ({exception.GetType().Name}: {exception.Message})");
            return false;
        }
        finally
        {
            // The zip goes once used; a .part stays, so the next try continues it.
            try { File.Delete(target); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
    }
#endif
}

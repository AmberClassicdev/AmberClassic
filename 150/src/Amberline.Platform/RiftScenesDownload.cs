using System.Security.Cryptography;
using Amberline.Platform.Folders;

namespace Amberline.Platform;

/// <summary>
/// NOT RETAIL (1.0.0.150 line): the host's side of the autumn and winter rifts (<see cref="RiftScenePack"/>). The game servers read LEVELS/Map2 and
/// LEVELS/Map6 from the host's game folder; when the Platform starts and they are not there, it fetches the same pinned zip as the players, beside its other
/// work: the two tiles are offered (<see cref="PlatformStoreCalendar.OpenMapIds"/>) once both folders are in place.
/// </summary>
public static class RiftScenesDownload
{
    /// <summary>Whether the host's game folder has the pack's folder for a map; the tests set their own.</summary>
    public static Func<int, bool> HasMap { get; set; } = map => RiftScenePack.InstalledMap(Amberline.Data.GameDataPaths.ResolveRoot(), Amberline.Data.GameDataPaths.MapFolder(map));

    /// <summary>True when both maps are in <paramref name="root"/> afterwards (found, or fetched now); false with <paramref name="log"/> saying why.</summary>
    public static async Task<bool> EnsureAsync(string root, Action<string> log, Uri? address = null, string? sha256 = null, CancellationToken cancel = default)
    {
        if (RiftScenePack.Installed(root)) return true;
        var from = address ?? RiftScenePack.Address;
        var work = Path.Combine(Path.GetTempPath(), "amberline-maps-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(work);
            var zip = Path.Combine(work, "maps.zip");
            log($"The autumn and winter maps are not in {root}; downloading them from {(from.IsFile ? from.LocalPath : from.Host)}.");
            if (from.IsFile) File.Copy(from.LocalPath, zip);
            else
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(60) };
                await using var input = await http.GetStreamAsync(from, cancel);
                await using var output = File.Create(zip);
                await input.CopyToAsync(output, cancel);
            }
            string actual;
            await using (var stream = File.OpenRead(zip)) actual = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancel));
            if (!actual.Equals(sha256 ?? RiftScenePack.Sha256, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("The downloaded maps do not match their SHA-256.");
            RiftScenePack.Unpack(zip, root, cancel);
            log("The autumn and winter maps are installed; custom games offer them from the next login.");
            return RiftScenePack.Installed(root);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or HttpRequestException or InvalidDataException or OperationCanceledException)
        {
            log($"The autumn and winter maps could not be installed, so custom games do not offer them: {error.Message}");
            return false;
        }
        finally { try { Directory.Delete(work, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
    }
}

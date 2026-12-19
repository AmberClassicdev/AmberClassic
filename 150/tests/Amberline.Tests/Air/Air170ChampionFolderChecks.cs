using Amberline.Data;
using Amberline.Platform;

namespace Amberline.Tests.Air;

/// <summary>
/// 1.0.0.150 line (19 December 2026): the home host restarts the Platform inside one process after a settings change; each start sets
/// <c>AIR_CLIENT_ROOT</c> to its AIR folder, and the champion lists (AIR grid, store, champion select) must follow that folder rather than
/// the one the process read first.
/// </summary>
public static class Air170ChampionFolderChecks
{
    [Check("server.p150-champion-list-follows-the-air-folder-of-each-start")]
    public static void ChampionListFollowsTheAirFolderOfEachStart()
    {
        var shipped = AirChampionData.ResolveSwf();
        var previous = Environment.GetEnvironmentVariable("AIR_CLIENT_ROOT");
        var root = Path.Combine(Path.GetTempPath(), "p150-air-folders-" + Guid.NewGuid().ToString("N"));
        string Folder(string name)
        {
            var swfs = Path.Combine(root, name, "assets", "swfs");
            Directory.CreateDirectory(swfs);
            File.Copy(shipped, Path.Combine(swfs, "AirGeneratedContent.swf"));
            return Path.Combine(root, name);
        }
        try
        {
            var first = Folder("first");
            var second = Folder("second");
            Environment.SetEnvironmentVariable("AIR_CLIENT_ROOT", first);
            AirGameDtos.ReloadChampionsIfTheAirFolderChanged();
            var count = AirGameDtos.AllChampionNames.Count;
            TestAssert.True(ChampionCatalog.LoadedFrom!.StartsWith(first, StringComparison.OrdinalIgnoreCase), "the first start reads its folder");
            TestAssert.False(AirGameDtos.ReloadChampionsIfTheAirFolderChanged(), "the same folder is not read again");

            Environment.SetEnvironmentVariable("AIR_CLIENT_ROOT", second);
            TestAssert.True(AirGameDtos.ReloadChampionsIfTheAirFolderChanged(), "another folder drops the rows of the first");
            TestAssert.Equal(count, AirGameDtos.AllChampionNames.Count, "the lists are read again");
            TestAssert.True(ChampionCatalog.LoadedFrom!.StartsWith(second, StringComparison.OrdinalIgnoreCase), "the next start reads its own folder");
            TestAssert.Equal(ChampionCatalog.All.Count, AirGameDtos.AllChampionNames.Count, "the AIR grid list is the catalog's");
        }
        finally
        {
            Environment.SetEnvironmentVariable("AIR_CLIENT_ROOT", previous);
            AirGameDtos.ReloadChampionsIfTheAirFolderChanged();
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }
}

using System.Security.Cryptography;
using Amberline.Platform;

namespace Amberline.Tests.Air;

/// <summary>
/// 1.0.0.150: the setup page's game folder check asks for this line's maps (LEVELS Map1, Map3, Map4, Map8, Map10) and not for Map2, which the
/// 1.0.0.150 game does not ship (a host who installed from the repository was asked for Map2 and copied it from the 1.0.0.126 game).
/// A stand-in executable and the check's SHA-256 test seam are used, so no real game folder is read.
/// </summary>
public static class HostGameFolderMapsChecks
{
    [Check("server.host-game-folder-150-maps")]
    public static void TheGameFolderNeedsTheMapsOfThisLine()
    {
        var listed = (string[])typeof(HostFolders).GetField("GameFolders", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.GetValue(null)!;
        TestAssert.True(!listed.Contains(@"LEVELS\Map2") && listed.Contains(@"LEVELS\Map10"), $"the maps asked for: {string.Join(", ", listed)}");
        if (!OperatingSystem.IsWindows())
        {
            Console.WriteLine("skipped: the folder check's names use backslashes, the folder part runs on Windows only");
            return;
        }
        var root = Path.Combine(Path.GetTempPath(), "amberline-maps-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(root);
            var exe = Path.Combine(root, "League of Legends.exe");
            File.WriteAllText(exe, "stand-in");
            var setup = new FolderSetup { GameSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(exe))) };
            foreach (var name in new[] { @"DATA\Scripts", @"DATA\BuildingBlocks", @"LEVELS\Map1", @"LEVELS\Map3", @"LEVELS\Map4", @"LEVELS\Map8" })
                Directory.CreateDirectory(Path.Combine(root, name));

            var without10 = HostFolders.Check(FolderKind.Game, root, setup);
            TestAssert.True(!without10.Ok && without10.Problem!.Contains(@"LEVELS\Map10", StringComparison.Ordinal), $"Map10 is asked for: {without10.Problem}");

            Directory.CreateDirectory(Path.Combine(root, @"LEVELS\Map10"));
            var noScripts = HostFolders.Check(FolderKind.Game, root, setup);
            TestAssert.True(!noScripts.Ok && noScripts.Problem!.Contains("(A-FILES-08)", StringComparison.Ordinal), $"no server scripts beside the game is refused: {noScripts.Problem}");
            Directory.CreateDirectory(Path.Combine(root, "projects", "lol_game_client", "releases", "0.0.0.68", "DATA", "Spells"));
            var complete = HostFolders.Check(FolderKind.Game, root, setup);
            TestAssert.True(complete.Ok, $"a 1.0.0.150 game folder without Map2 is refused: {complete.Problem}");
        }
        finally { Directory.Delete(root, true); }
    }

    [Check("server.host-game-folder-150-server-scripts-warning")]
    public static void AGameFolderWithoutServerScriptsIsWarnedAbout()
    {
        var root = Path.Combine(Path.GetTempPath(), "amberline-scripts-" + Guid.NewGuid().ToString("N"));
        try
        {
            var game = Path.Combine(root, "projects", "lol_game_client", "releases", "0.0.0.51");
            Directory.CreateDirectory(game);
            TestAssert.True(HostFolders.ServerScriptsWarning(game) is { } warning && warning.Contains("summoner spells", StringComparison.Ordinal),
                "no server scripts beside the game: a warning");
            Directory.CreateDirectory(Path.Combine(root, "projects", "lol_game_client", "releases", "0.0.0.68", "DATA", "Spells"));
            TestAssert.True(HostFolders.ServerScriptsWarning(game) is null, "the release 0.0.0.68 beside the game: no warning");
        }
        finally { Directory.Delete(root, true); }
    }
}

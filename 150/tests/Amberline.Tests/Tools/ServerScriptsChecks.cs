using Amberline.Core;
using Amberline.Data;
using Amberline.Platform;

namespace Amberline.Tests.Tools;

/// <summary>
/// 1.0.0.150 line: the gameplay scripts come with the 1.0.0.150 installation, as the game project's release 0.0.0.68 beside the game
/// (GameDataPaths.FindServerScripts). No other game install is read.
/// </summary>
public static class ServerScriptsChecks
{
    [Check("server.p150-merge-without-server-scripts-keeps-stubs")]
    public static void TheMergeWithoutTheServerScriptsKeepsTheStubs()
    {
        var root = Environment.GetEnvironmentVariable("GAME_DATA_ROOT") ?? "";
        if (!File.Exists(Path.Combine(root, "DATA", "Spells", "BrandWildfire.luaobj")))
        {
            Console.WriteLine($"skipped: no 1.0.0.150 game folder with BrandWildfire.luaobj at GAME_DATA_ROOT ({root})");
            return;
        }
        var paths = new GameDataPaths(root, scriptsRoot: " ");
        TestAssert.True(paths.ScriptsRoot is null, "a blank scripts root means none");
        TestAssert.True(File.Exists(paths.Data("Spells/BrandWildfire.luaobj")), "the merged folder is built and holds the stub");
    }

    [Check("server.p150-finds-the-server-scripts-beside-the-game")]
    public static void TheServerScriptsAreFoundBesideTheGame()
    {
        var temp = Path.Combine(Path.GetTempPath(), "amberline-p150-scripts-" + Guid.NewGuid().ToString("N"));
        try
        {
            // The installer's layout: the language project and the server scripts in the game folder's projects folder.
            var game = Directory.CreateDirectory(Path.Combine(temp, "game", "DATA")).Parent!.FullName;
            TestAssert.True(GameDataPaths.FindServerScripts(game) is null, "a game folder alone has none");
            TestAssert.True(ServerScripts.Describe(game).Contains("NOT FOUND", StringComparison.Ordinal), "the start log says so");
            Directory.CreateDirectory(Path.Combine(game, "projects", "lol_game_client", "releases", "0.0.0.67", "DATA", "Spells"));
            TestAssert.True(GameDataPaths.FindServerScripts(game) is null, "another release is not taken");
            var release = Directory.CreateDirectory(Path.Combine(game, "projects", "lol_game_client", "releases", "0.0.0.68", "DATA", "Spells"))
                .Parent!.Parent!.FullName;
            TestAssert.Equal(release, GameDataPaths.FindServerScripts(game), "the release in the game's projects folder");
            TestAssert.Equal(release, new GameDataPaths(game).ScriptsRoot, "a GameDataPaths of that game reads its scripts there");
            TestAssert.Equal(release, new GameDataPaths(game).ForMap(GameMaps.CrystalScar).ScriptsRoot, "and so does every map of it");

            // A RADS tree: the game is release 0.0.0.133's deploy folder, the scripts its project's release 0.0.0.68 (archive layout, files/).
            var rads = Path.Combine(temp, "RADS", "projects", "lol_game_client", "releases");
            var deploy = Directory.CreateDirectory(Path.Combine(rads, "0.0.0.133", "deploy", "DATA")).Parent!.FullName;
            var files = Directory.CreateDirectory(Path.Combine(rads, "0.0.0.68", "files", "DATA", "Spells")).Parent!.Parent!.FullName;
            TestAssert.Equal(files, GameDataPaths.FindServerScripts(deploy), "a RADS tree's release, in its files folder");
        }
        finally { Directory.Delete(temp, true); }
    }

    [Check("server.p150-masteries-without-en-us-texts")]
    public static void TheMasteriesLoadWithoutTheEnglishTexts()
    {
        var root = Environment.GetEnvironmentVariable("GAME_DATA_ROOT") ?? "";
        if (!File.Exists(Path.Combine(root, "DATA", "Talents", "TalentTree.xml")) && !File.Exists(Path.Combine(root, "DATA", "Menu", "fontconfig_en_Scaleform4.txt")))
        {
            Console.WriteLine($"skipped: no 1.0.0.150 game folder at GAME_DATA_ROOT ({root})");
            return;
        }
        var catalog = new MasteryCatalog(new GameDataPaths(root, scriptsRoot: " "));
        TestAssert.True(catalog.TryGet(211, out var mastery), "the season 3 tree loads");
        TestAssert.True(mastery.DisplayName.Length > 0, "a name, the English one or the fallback");
    }
}

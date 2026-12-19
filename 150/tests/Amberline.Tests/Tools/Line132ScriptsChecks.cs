using Amberline.Data;
using Amberline.Platform;

namespace Amberline.Tests.Tools;

/// <summary>
/// 1.0.0.150 line (19 December 2026): without GAME_SCRIPTS_ROOT the merge copies the release's stubs instead of failing on a patch (the host's
/// setup answered 500), and the Platform finds the Amberline 132 install's game through its pointer.
/// </summary>
public static class Line132ScriptsChecks
{
    [Check("server.p150-merge-without-132-scripts-keeps-stubs")]
    public static void TheMergeWithoutThe132ScriptsKeepsTheStubs()
    {
        var root = Environment.GetEnvironmentVariable("GAME_DATA_ROOT") ?? "";
        if (!File.Exists(Path.Combine(root, "DATA", "Spells", "BrandWildfire.luaobj")))
        {
            Console.WriteLine($"skipped: no 1.0.0.150 game folder with BrandWildfire.luaobj at GAME_DATA_ROOT ({root})");
            return;
        }
        var paths = new GameDataPaths(root, scriptsRoot: " ");
        TestAssert.True(File.Exists(paths.Data("Spells/BrandWildfire.luaobj")), "the merged folder is built and holds the stub");
    }

    [Check("server.p150-finds-the-132-install-game")]
    public static void TheAmberline132InstallsGameIsFound()
    {
        var temp = Path.Combine(Path.GetTempPath(), "amberline-p150-132-" + Guid.NewGuid().ToString("N"));
        try
        {
            var appData = Directory.CreateDirectory(Path.Combine(temp, "appdata")).FullName;
            TestAssert.True(Line132Scripts.Find(appData, Path.Combine(temp, "none")) is null, "no pointer, nothing found");
            var install = Directory.CreateDirectory(Path.Combine(temp, "Amberline 132")).FullName;
            File.WriteAllText(Path.Combine(install, "amberline-132-install.json"), "{}");
            Directory.CreateDirectory(Path.Combine(appData, "Amberline 132"));
            File.WriteAllText(Path.Combine(appData, "Amberline 132", "install.json"),
                System.Text.Json.JsonSerializer.Serialize(new { folder = install }));
            var game = Directory.CreateDirectory(Path.Combine(install, "game", "DATA")).Parent!.FullName;
            File.WriteAllText(Path.Combine(game, "League of Legends.exe"), "not the game");
            TestAssert.True(Line132Scripts.Find(appData, Path.Combine(temp, "none")) is null, "an executable that is not 1.0.0.132's is refused");
            var sha = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData("not the game"u8.ToArray()));
            TestAssert.True(Line132Scripts.Is132Game(game, sha), "the folder is checked by its executable's digest");
            // Without a pointer, the setup's default folder is tried; its game is checked the same way.
            File.Delete(Path.Combine(appData, "Amberline 132", "install.json"));
            TestAssert.True(Line132Scripts.Find(appData, install) is null, "the default folder's game is refused by the digest too");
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

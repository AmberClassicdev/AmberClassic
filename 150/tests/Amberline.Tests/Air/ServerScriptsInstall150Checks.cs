using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Amberline.AirCompanion;
using Amberline.Data;
using Amberline.Platform;

namespace Amberline.Tests.Air;

/// <summary>
/// 1.0.0.150 line (19 December 2026): only the 1.0.0.150 installation is needed. The server scripts (the game project's release 0.0.0.68) come
/// in the client bundle beside its game, and the host's install puts them beside the installed game, where the server finds them
/// (<see cref="GameDataPaths.FindServerScripts"/>). Every folder is synthetic and temporary.
/// </summary>
public static class ServerScriptsInstall150Checks
{
    [Check("air.p150-server-scripts-beside-the-game")]
    public static void TheServerScriptsBesideTheGameAreFound()
    {
        var temp = Path.Combine(Path.GetTempPath(), "amberline-p150-scripts-" + Guid.NewGuid().ToString("N"));
        try
        {
            // The game as the project's release 0.0.0.51: the sibling release 0.0.0.68, once it holds DATA/Spells.
            var game = Directory.CreateDirectory(Path.Combine(temp, "projects", "lol_game_client", "releases", "0.0.0.51")).FullName;
            var sibling = Path.Combine(temp, "projects", "lol_game_client", "releases", "0.0.0.68");
            TestAssert.True(FolderMove.ServerScripts(game) is null, "nothing beside the game");
            Directory.CreateDirectory(Path.Combine(sibling, "LEVELS"));
            TestAssert.True(FolderMove.ServerScripts(game) is null, "a release without DATA/Spells does not count");
            Directory.CreateDirectory(Path.Combine(sibling, "DATA", "Spells"));
            TestAssert.Equal(sibling, FolderMove.ServerScripts(game), "the sibling release");
            TestAssert.Equal(sibling, GameDataPaths.FindServerScripts(game), "where the server reads them");

            // A loose game folder: beside it in projects, or right beside it; never inside it (the game folder moves whole).
            var loose = Directory.CreateDirectory(Path.Combine(temp, "loose", "jeu")).FullName;
            Directory.CreateDirectory(Path.Combine(loose, "projects", "lol_game_client", "releases", "0.0.0.68", "DATA", "Spells"));
            TestAssert.True(FolderMove.ServerScripts(loose) is null, "inside the game folder does not count");
            var besideProjects = Path.Combine(temp, "loose", "projects", "lol_game_client", "releases", "0.0.0.68");
            Directory.CreateDirectory(Path.Combine(besideProjects, "files", "DATA", "Spells"));
            TestAssert.Equal(besideProjects, FolderMove.ServerScripts(loose), "in projects beside the game, DATA in its files folder");
            Directory.Delete(Path.Combine(temp, "loose", "projects"), true);
            var beside = Path.Combine(temp, "loose", "lol_game_client", "releases", "0.0.0.68");
            Directory.CreateDirectory(Path.Combine(beside, "DATA", "Spells"));
            TestAssert.Equal(beside, FolderMove.ServerScripts(loose), "right beside the game");
        }
        finally { Directory.Delete(temp, true); }
    }

    /// <summary>
    /// <c>--client-zip</c> with the 1.0.0.150 bundle's layout: the server scripts below the bundle's game folder come into the install beside the
    /// game, and the installed game finds them; the players' unpack leaves them out (a player never runs the server).
    /// </summary>
    [Check("server.p150-client-zip-brings-the-server-scripts", TimeoutSeconds = 180)]
    public static void TheClientZipBringsTheServerScripts() => ClientZipAsync().GetAwaiter().GetResult();

    private static async Task ClientZipAsync()
    {
        if (!OperatingSystem.IsWindows()) return;
        var root = AirBootstrapChecks.TemporaryDirectory("league-p150-scripts-zip");
        try
        {
            var downloads = Path.Combine(root, "downloads");
            var air = Path.Combine(downloads, "lol_air_client");
            AirStockLayoutFixture.Write(air);
            var game = Path.Combine(downloads, "game");
            WriteFile(Path.Combine(game, "DATA", "CFG", "Locale.cfg"), "[General]\r\nLanguageLocaleRegion=en_US\r\n");
            Directory.CreateDirectory(Path.Combine(game, "LEVELS", "Map1"));
            File.WriteAllBytes(Path.Combine(game, "League of Legends.exe"), RandomNumberGenerator.GetBytes(64 * 1024));
            var language = Path.Combine(downloads, "projects", "lol_game_client_en_us");
            WriteFile(Path.Combine(language, "releases", "0.0.0.112", "DATA", "Menu", "fontconfig_en_US.txt"), "stand-in");
            var scripts = Path.Combine(downloads, "scripts");
            WriteFile(Path.Combine(scripts, "DATA", "Spells", "Disintegrate.luaobj"), "stand-in");
            WriteFile(Path.Combine(scripts, "LEVELS", "Map1", "Scripts", "LevelScript.luaobj"), "stand-in");
            var pins = (Sha256(Path.Combine(game, "League of Legends.exe")), Sha256(Path.Combine(air, "LolClient.exe")));

            const string top = "patch-1.0.0.150-client-bundle/";
            var zip = ClientZipChecks.Bundle(Path.Combine(root, "client bundle.zip"), top, game, [language], air, null);
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Update))
                foreach (var file in Directory.EnumerateFiles(scripts, "*", SearchOption.AllDirectories))
                    archive.CreateEntryFromFile(file, top + "game/projects/lol_game_client/releases/0.0.0.68/" + Path.GetRelativePath(scripts, file).Replace('\\', '/'));

            var folder = Path.Combine(root, "Amberline 150");
            var screen = new StringWriter();
            var local = Path.Combine(root, "profile", "Local");
            var install = new HostInstall(HostPaths.Resolve(null, local, Path.Combine(HostInstallChecks.Release(Path.Combine(root, "zip-0.1.6"), "0.1.6"), "platform") + Path.DirectorySeparatorChar),
                local, Path.Combine(root, "profile", "Desktop"), screen)
            {
                Folder = folder,
                Clients = new(null, null, DeleteOriginals: false, Zip: zip),
                Confirm = () => true,
                Start = _ => Task.FromResult(true),
                Rules = new([], []),
                Pins = pins,
                LauncherSha256 = ClassicLauncherFiles.LauncherSha256,
            };
            TestAssert.Equal(null, install.Check(), "the new folder is accepted");
            TestAssert.Equal(0, await install.RunAsync(), screen.ToString());

            var installedGame = Path.Combine(folder, FolderMove.GameRelease);
            var installedScripts = Path.Combine(folder, FolderMove.ServerScriptsRelease);
            TestAssert.Equal(HostInstallChecks.Snapshot(scripts), HostInstallChecks.Snapshot(installedScripts), "the server scripts came in beside the game");
            TestAssert.Equal(installedScripts, GameDataPaths.FindServerScripts(installedGame), "the server finds them from the installed game");
            TestAssert.True(Directory.Exists(Path.Combine(folder, "game", "projects", "lol_game_client_en_us", "releases", "0.0.0.112", "DATA")), "and the language project");
            using (var settings = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "data", "platform.json"))))
                TestAssert.True(string.Equals(Path.GetFullPath(installedGame), Path.GetFullPath(settings.RootElement.GetProperty("dataRoot").GetString()!), StringComparison.OrdinalIgnoreCase),
                    "platform.json names the game inside");
            TestAssert.False(Directory.Exists(folder + ".client-zip"), "no staging folder is left");

            // The players' unpack (the shared code) takes the game, its language and the AIR client, never the server scripts.
            var staging = Path.Combine(root, "player.client-zip");
            var unpacked = Amberline.AirCompanion.ClientZip.Unpack(zip, staging, launcher: false);
            TestAssert.False(Directory.Exists(Path.Combine(Path.GetDirectoryName(unpacked.Game)!, "0.0.0.68")), "a player's unpack leaves the server scripts out");
            Amberline.AirCompanion.ClientZip.Remove(staging);
        }
        finally { HostModeChecks.Delete(root); }
    }

    private static void WriteFile(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private static string Sha256(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
}

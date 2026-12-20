using Amberline.AirCompanion;
using Amberline.Platform;

namespace Amberline.Tests.Air;

/// <summary>
/// The owner's ask of 20 December 2026 (a new player gets every missing file): the two Windows runtimes the 1.0.0.150 game needs
/// (<see cref="GameRuntimes"/>) are found where Windows keeps them, and Settings warns while the shared game has no voice bank
/// (<see cref="HostFileShare.HasVoices"/>). Synthetic folders only; nothing is downloaded or run.
/// </summary>
public static class GameRuntimesChecks
{
    [Check("air.p150-game-runtimes-found")]
    public static void TheRuntimesAreFoundInTheSystemFolderTheSideBySideStoreOrTheGameFolder()
    {
        var root = Path.Combine(Path.GetTempPath(), "p150-runtimes-" + Guid.NewGuid().ToString("N"));
        try
        {
            var windows = Path.Combine(root, "Windows");
            var system = Path.Combine(windows, "SysWOW64");
            var game = Path.Combine(root, "game");
            Directory.CreateDirectory(system);
            Directory.CreateDirectory(game);
            Directory.CreateDirectory(Path.Combine(windows, "WinSxS"));
            TestAssert.True(!GameRuntimes.HasD3dx9(system) && !GameRuntimes.HasD3dx9(game), "an empty folder has no d3dx9_39.dll");
            File.WriteAllText(Path.Combine(game, "d3dx9_39.dll"), "");
            TestAssert.True(GameRuntimes.HasD3dx9(game), "the game's own d3dx9_39.dll counts");

            TestAssert.True(!GameRuntimes.HasVc80(windows, game), "an empty WinSxS has no VC80 CRT");
            // Older than the 762 the game's manifest names: not enough.
            Assembly(windows, "8.0.50727.42_none_db5f52fb98cb24ad", dlls: true);
            TestAssert.True(!GameRuntimes.HasVc80(windows), "8.0.50727.42 is older than the game's 8.0.50727.762");
            // The right version without its DLLs (a broken store): not enough.
            Assembly(windows, "8.0.50727.6195_none_d09154e044272b9a", dlls: false);
            TestAssert.True(!GameRuntimes.HasVc80(windows), "an assembly folder without msvcr80.dll and msvcp80.dll does not count");
            Assembly(windows, "8.0.50727.762_none_10b2f55f9bffb8f8", dlls: true);
            TestAssert.True(GameRuntimes.HasVc80(windows), "8.0.50727.762 with its DLLs counts");

            var other = Path.Combine(root, "Other");
            Directory.CreateDirectory(Path.Combine(other, "WinSxS"));
            Directory.CreateDirectory(Path.Combine(game, "Microsoft.VC80.CRT"));
            File.WriteAllText(Path.Combine(game, "Microsoft.VC80.CRT", "Microsoft.VC80.CRT.manifest"), "");
            TestAssert.True(GameRuntimes.HasVc80(other, game), "a private Microsoft.VC80.CRT assembly beside the game counts");

            if (!OperatingSystem.IsWindows()) TestAssert.Equal(0, GameRuntimes.Missing(game).Count, "nothing is fetched off Windows");
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); }
    }

    [Check("air.p150-game-runtimes-pinned")]
    public static void ThePackagesArePinnedMicrosoftDownloads()
    {
        foreach (var package in new[] { GameRuntimes.DirectX, GameRuntimes.VisualC })
        {
            TestAssert.True(package.Url.StartsWith("https://download.microsoft.com/", StringComparison.Ordinal), package.Url);
            TestAssert.True(package.Size > 0 && package.Sha256.Length == 64 && package.Sha256.All(char.IsAsciiHexDigitUpper), package.Name);
        }
    }

    [Check("server.p150-share-warns-without-voices")]
    public static void SettingsWarnsWhileTheSharedGameHasNoVoiceBank()
    {
        const string release = "game/projects/lol_game_client/releases/0.0.0.51";
        const string language = "game/projects/lol_game_client_en_us/releases/0.0.0.112";
        TestAssert.True(!HostFileShare.HasVoices([release + "/League of Legends.exe", language + "/DATA/Menu/fontconfig_en_US.txt"]),
            "the small language zip of 0.1.1-0.1.5 (fontconfig only) has no voices");
        TestAssert.True(HostFileShare.HasVoices([release + "/League of Legends.exe", language + "/DATA/Sounds/FMOD/LoL_Audio_en_US.fev"]),
            "the language project's voice bank counts");
        TestAssert.True(HostFileShare.HasVoices([release + "/DATA/Sounds/FMOD/LoL_Audio_en_US.fev"]), "a voice bank in the release counts");
        TestAssert.True(!HostFileShare.HasVoices(["air/DATA/Sounds/FMOD/LoL_Audio_en_US.fev"]), "only the game's files count");
    }

    private static void Assembly(string windows, string suffix, bool dlls)
    {
        var folder = Path.Combine(windows, "WinSxS", "x86_microsoft.vc80.crt_1fc8b3b9a1e18e3b_" + suffix);
        Directory.CreateDirectory(folder);
        if (!dlls) return;
        File.WriteAllText(Path.Combine(folder, "msvcr80.dll"), "");
        File.WriteAllText(Path.Combine(folder, "msvcp80.dll"), "");
    }
}

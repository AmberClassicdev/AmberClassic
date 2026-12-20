using Amberline.AirCompanion;

namespace Amberline.Tests.Air;

/// <summary>
/// The owner's ask of 20 December 2026 (DXVK for a smoother game, on for every Windows player, taken off by itself when the game fails with it):
/// <see cref="GameDxvk"/>. Synthetic game folders; nothing is downloaded and no Vulkan is asked. The archive step runs on DXVK's real release
/// archive only when AMBERLINE_DXVK_ARCHIVE names it (it is not in the repository).
/// </summary>
public static class GameDxvkChecks
{
    private static string NewGame()
    {
        var game = Path.Combine(Path.GetTempPath(), "p150-dxvk-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(game, "Logs", "Game - R3d Logs"));
        return game;
    }

    private static string NoDownload(GameDxvk.Release release) => throw new IOException("no download in the checks");

    [Check("air.p150-dxvk-stays-off-where-it-cannot-run")]
    public static void DxvkStaysOffWhereItCannotRun()
    {
        var game = NewGame();
        try
        {
            var dll = Path.Combine(game, GameDxvk.DllName);
            TestAssert.True(GameDxvk.Apply(game, () => null, NoDownload, windowsNotWine: false).StartsWith("off", StringComparison.Ordinal), "Wine or not Windows: off");
            TestAssert.True(!File.Exists(dll), "nothing is put on Wine");

            var noVulkan = GameDxvk.Apply(game, () => "no Vulkan driver (vulkan-1.dll)", NoDownload, windowsNotWine: true);
            TestAssert.True(noVulkan.Contains("no Vulkan driver", StringComparison.Ordinal), noVulkan);
            TestAssert.True(!File.Exists(Path.Combine(game, GameDxvk.StateFile)), "a missing Vulkan is asked again at the next start, not written down");

            var failed = GameDxvk.Apply(game, () => null, NoDownload, windowsNotWine: true);
            TestAssert.True(failed.StartsWith("not used this start (download", StringComparison.Ordinal), failed);
            TestAssert.True(!File.Exists(dll), "a failed download leaves no d3d9.dll");

            File.WriteAllText(dll, "the player's own wrapper");
            var own = GameDxvk.Apply(game, () => null, NoDownload, windowsNotWine: true);
            TestAssert.True(own.Contains("its own d3d9.dll", StringComparison.Ordinal), own);
            TestAssert.Equal("the player's own wrapper", File.ReadAllText(dll), "the player's own d3d9.dll is left as it is");

            File.Delete(dll);
            File.WriteAllText(Path.Combine(game, GameDxvk.StateFile), "off the game crashed with it (x)\r\n");
            var off = GameDxvk.Apply(game, () => null, NoDownload, windowsNotWine: true);
            TestAssert.True(off.StartsWith("off on this PC (the game crashed with it (x))", StringComparison.Ordinal), off);
        }
        finally { Directory.Delete(game, recursive: true); }
    }

    [Check("air.p150-dxvk-failures-after-it-was-put")]
    public static void OnlyFailuresAfterItWasPutCount()
    {
        var game = NewGame();
        try
        {
            var since = DateTime.UtcNow.AddMinutes(-10);
            var logs = Path.Combine(game, "Logs", "Game - R3d Logs");

            var oldCrash = Path.Combine(game, "2026-12-19_17-34-17_League of Legends.log");
            File.WriteAllText(oldCrash, "League of Legends caused ACCESS_VIOLATION in module League of Legends");
            File.SetLastWriteTimeUtc(oldCrash, since.AddHours(-1));
            var goodLog = Path.Combine(logs, "2026-12-20_21-19-15_r3dlog.txt");
            File.WriteAllText(goodLog, "r3dRenderLayer::SetMode: Creating d3d device\r\nr3dRenderLayer::SetMode exit successfully\r\nExiting WinMain\r\n");
            TestAssert.True(GameDxvk.FailureSince(game, since) is null, "a crash before DXVK was put and a good game do not count");

            var badLog = Path.Combine(logs, "2026-12-20_21-30-00_r3dlog.txt");
            File.WriteAllText(badLog, "r3dRenderLayer::SetMode: Creating d3d device\r\nr3dRenderLayer::SetMode: Failed to create device, aborting\r\n");
            File.SetLastWriteTimeUtc(badLog, since.AddHours(-1));
            TestAssert.True(GameDxvk.FailureSince(game, since) is null, "a device failure written before DXVK was put does not count");
            File.SetLastWriteTimeUtc(badLog, since.AddMinutes(1));
            var device = GameDxvk.FailureSince(game, since);
            TestAssert.True(device is not null && device.Contains("Failed to create device", StringComparison.Ordinal), device ?? "null");

            File.Delete(badLog);
            var crash = Path.Combine(game, "2026-12-20_21-40-00_League of Legends.log");
            File.WriteAllText(crash, "League of Legends caused ACCESS_VIOLATION in module d3d9");
            var crashed = GameDxvk.FailureSince(game, since);
            TestAssert.True(crashed is not null && crashed.Contains("crashed", StringComparison.Ordinal), crashed ?? "null");

            TestAssert.Equal(since, GameDxvk.ReadState(WriteState(game, "on " + since.ToString("o"))).Since, "the time it was put is read back");
            TestAssert.True(GameDxvk.ReadState(WriteState(game, "off why")).Off == "why", "off and its reason are read back");
        }
        finally { Directory.Delete(game, recursive: true); }
    }

    private static string WriteState(string game, string text)
    {
        var path = Path.Combine(game, GameDxvk.StateFile);
        File.WriteAllText(path, text + "\r\n");
        return path;
    }

    [Check("air.p150-dxvk-put-then-taken-off")]
    public static void DxvkIsPutFromTheReleaseArchiveThenTakenOffAfterACrash()
    {
        var archive = Environment.GetEnvironmentVariable("AMBERLINE_DXVK_ARCHIVE");
        TestAssert.True(GameDxvk.Pinned.Url.StartsWith("https://github.com/doitsujin/dxvk/releases/download/", StringComparison.Ordinal), GameDxvk.Pinned.Url);
        if (string.IsNullOrEmpty(archive) || !File.Exists(archive)) return;
        var game = NewGame();
        try
        {
            var dll = Path.Combine(game, GameDxvk.DllName);
            var put = GameDxvk.Apply(game, () => null, _ => archive, windowsNotWine: true);
            TestAssert.True(put.StartsWith("on (DXVK 2.7.1 put", StringComparison.Ordinal), put);
            TestAssert.True(GameDxvk.IsOurs(dll), "the pinned x32 d3d9.dll is beside the game");
            var again = GameDxvk.Apply(game, () => null, NoDownload, windowsNotWine: true);
            TestAssert.True(again.StartsWith("on (DXVK 2.7.1, since", StringComparison.Ordinal), again);

            File.WriteAllText(Path.Combine(game, "2099-01-01_00-00-00_League of Legends.log"), "League of Legends caused ACCESS_VIOLATION");
            var taken = GameDxvk.Apply(game, () => null, NoDownload, windowsNotWine: true);
            TestAssert.True(taken.StartsWith("taken off: the game crashed with it", StringComparison.Ordinal), taken);
            TestAssert.True(!File.Exists(dll), "d3d9.dll is removed after a crash with it");
            var stays = GameDxvk.Apply(game, () => null, _ => archive, windowsNotWine: true);
            TestAssert.True(stays.StartsWith("off on this PC", StringComparison.Ordinal) && !File.Exists(dll), stays);
        }
        finally { Directory.Delete(game, recursive: true); }
    }
}

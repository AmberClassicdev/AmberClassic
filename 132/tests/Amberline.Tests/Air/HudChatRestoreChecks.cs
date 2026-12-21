using System.Security.Cryptography;
using Amberline.AirCompanion;

namespace Amberline.Tests;

public static class HudChatRestoreChecks
{
    /// <summary>
    /// The player tool puts the stock chat movie back (HudChatRestore, the practice panel's removal): a changed HudChat.gfx is replaced by its
    /// HudChat.gfx.before-practice copy when that copy is the stock file, and the copy is removed; a copy that is not the stock file is left alone,
    /// and a folder without a copy is not touched. Needs the player's game files (GAME_DATA_ROOT, the release folder).
    /// </summary>
    [Check("air.hud-chat-restore")]
    public static void StockChatMovieComesBackFromItsCopy()
    {
        var release = Environment.GetEnvironmentVariable("GAME_DATA_ROOT") ?? throw new InvalidOperationException("GAME_DATA_ROOT is not set");
        var stock = File.ReadAllBytes(Path.Combine(release, "DATA", "Menu", "HudChat.gfx"));
        TestAssert.Equal(HudChatRestore.Stock, Convert.ToHexString(SHA256.HashData(stock)), "the release holds the stock chat movie");
        var folder = Path.Combine(Path.GetTempPath(), "hud-restore-" + Guid.NewGuid().ToString("N"));
        var menu = Directory.CreateDirectory(Path.Combine(folder, "DATA", "Menu")).FullName;
        try
        {
            var path = Path.Combine(menu, "HudChat.gfx");
            var backup = path + HudChatRestore.BackupSuffix;
            var changed = (byte[])stock.Clone();
            changed[^1] ^= 0xFF;

            File.WriteAllBytes(path, changed);
            TestAssert.Equal("HudChat.gfx as it is", HudChatRestore.Apply(folder), "no copy: nothing to do");
            TestAssert.Equal(Convert.ToHexString(changed), Convert.ToHexString(File.ReadAllBytes(path)));

            File.WriteAllBytes(backup, changed);
            TestAssert.Equal("HudChat.gfx left as it is (its copy is not the stock file)", HudChatRestore.Apply(folder));
            TestAssert.Equal(Convert.ToHexString(changed), Convert.ToHexString(File.ReadAllBytes(path)));
            TestAssert.True(File.Exists(backup), "a copy that is not the stock file is kept");

            File.WriteAllBytes(backup, stock);
            TestAssert.Equal("HudChat.gfx restored", HudChatRestore.Apply(folder));
            TestAssert.Equal(HudChatRestore.Stock, Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))), "the stock file is back");
            TestAssert.False(File.Exists(backup), "the copy is removed");
            TestAssert.Equal("HudChat.gfx as it is", HudChatRestore.Apply(folder), "a second run changes nothing");

            File.WriteAllBytes(backup, stock);
            TestAssert.Equal("HudChat.gfx stock (copy removed)", HudChatRestore.Apply(folder));
            TestAssert.False(File.Exists(backup));
        }
        finally { Directory.Delete(folder, recursive: true); }
    }
}

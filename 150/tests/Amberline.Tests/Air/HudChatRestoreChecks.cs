using System.Security.Cryptography;
using Amberline.AirCompanion;

namespace Amberline.Tests;

public static class HudChatRestoreChecks
{
    /// <summary>
    /// Owner, 20 December 2026: the practice tool is out of the 150 build. The player tool puts back the stock HudChat.gfx that earlier builds
    /// kept as HudChat.gfx.before-practice, only when that copy is the stock movie, and leaves any other file alone. Needs the player's game
    /// files (GAME_DATA_ROOT, the release folder).
    /// </summary>
    [Check("air.hud-chat-restored-without-practice-panel")]
    public static void TheStockChatMovieComesBack()
    {
        var release = Environment.GetEnvironmentVariable("GAME_DATA_ROOT") ?? throw new InvalidOperationException("GAME_DATA_ROOT is not set");
        var stock = File.ReadAllBytes(Path.Combine(release, "DATA", "Menu", "HudChat.gfx"));
        TestAssert.Equal(HudChatRestore.Stock, Convert.ToHexString(SHA256.HashData(stock)), "the release holds the stock chat movie");
        var folder = Path.Combine(Path.GetTempPath(), "hud-chat-restore-" + Guid.NewGuid().ToString("N"));
        var menu = Directory.CreateDirectory(Path.Combine(folder, "DATA", "Menu")).FullName;
        try
        {
            var path = Path.Combine(menu, "HudChat.gfx");
            var backup = path + ".before-practice";
            TestAssert.Equal("no DATA\\Menu\\HudChat.gfx", HudChatRestore.Apply(folder));
            var changed = (byte[])stock.Clone();
            changed[^1] ^= 0xFF;
            // An earlier build's panel: the changed movie with the stock copy beside it.
            File.WriteAllBytes(path, changed);
            File.WriteAllBytes(backup, stock);
            TestAssert.Equal("HudChat.gfx restored", HudChatRestore.Apply(folder));
            TestAssert.Equal(Convert.ToHexString(stock), Convert.ToHexString(File.ReadAllBytes(path)), "the stock movie is back");
            TestAssert.False(File.Exists(backup), "the kept copy is gone");
            TestAssert.Equal("HudChat.gfx stock", HudChatRestore.Apply(folder), "a second run changes nothing");
            // A changed movie without a stock copy, or with a copy that is not the stock file, is left as it is.
            File.WriteAllBytes(path, changed);
            TestAssert.Equal("HudChat.gfx left as it is (not the stock file, no stock copy)", HudChatRestore.Apply(folder));
            File.WriteAllBytes(backup, changed);
            TestAssert.Equal("HudChat.gfx left as it is (the kept copy is not the stock file)", HudChatRestore.Apply(folder));
            TestAssert.Equal(Convert.ToHexString(changed), Convert.ToHexString(File.ReadAllBytes(path)), "the file is untouched");
            // The stock movie with a leftover stock copy: the copy goes.
            File.WriteAllBytes(path, stock);
            File.WriteAllBytes(backup, stock);
            TestAssert.Equal("HudChat.gfx stock", HudChatRestore.Apply(folder));
            TestAssert.False(File.Exists(backup), "a leftover stock copy is removed");
        }
        finally { Directory.Delete(folder, recursive: true); }
    }
}

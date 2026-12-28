using System.IO.Compression;
using System.Security.Cryptography;
using Amberline.AirCompanion;

namespace Amberline.Tests;

public static class HudPracticePanelChecks
{
    /// <summary>
    /// The player tool's practice panel (HudPracticePanel): on the stock 1.0.0.132 HudChat.gfx it gives exactly the expected movie, keeps the
    /// stock file beside it, leaves a second run and a file that is not the stock one alone. Needs the player's game files (GAME_DATA_ROOT, the
    /// release folder) and the new tags: from the folder AMBERLINE_SERVER_PARTS names, else from the file host.
    /// </summary>
    [Check("air.hud-practice-panel")]
    public static void PracticePanelPatchesOnlyTheStockChatMovie()
    {
        var release = Environment.GetEnvironmentVariable("GAME_DATA_ROOT") ?? throw new InvalidOperationException("GAME_DATA_ROOT is not set");
        byte[] Part(string name, string sha) => Environment.GetEnvironmentVariable("AMBERLINE_SERVER_PARTS") is { Length: > 0 } parts
            ? ServerPart.Checked(name, File.ReadAllBytes(Path.Combine(parts, name)), sha) : ServerPart.Fetch(name, sha);
        var stock = File.ReadAllBytes(Path.Combine(release, "DATA", "Menu", "HudChat.gfx"));
        TestAssert.Equal(HudPracticePanel.Stock, Convert.ToHexString(SHA256.HashData(stock)), "the release holds the stock chat movie");
        var folder = Path.Combine(Path.GetTempPath(), "hud-practice-" + Guid.NewGuid().ToString("N"));
        var menu = Directory.CreateDirectory(Path.Combine(folder, "DATA", "Menu")).FullName;
        try
        {
            var path = Path.Combine(menu, "HudChat.gfx");
            File.WriteAllBytes(path, stock);
            TestAssert.Equal("HudChat.gfx changed", HudPracticePanel.Apply(folder, Part));
            var patched = File.ReadAllBytes(path);
            TestAssert.True(HudPracticePanel.IsPatched(patched), "the written movie is the expected one");
            TestAssert.True(patched[0] == (byte)'C' && patched[1] == (byte)'F' && patched[2] == (byte)'X' && patched[3] == stock[3], "a compressed Scaleform movie of the same version");
            TestAssert.Equal(Convert.ToHexString(stock), Convert.ToHexString(File.ReadAllBytes(path + ".before-practice")), "the stock file is kept");
            TestAssert.Equal("HudChat.gfx ready", HudPracticePanel.Apply(folder), "a second run changes nothing");
            TestAssert.Equal(Convert.ToHexString(patched), Convert.ToHexString(File.ReadAllBytes(path)));
            var other = (byte[])stock.Clone();
            other[^1] ^= 0xFF;
            File.WriteAllBytes(path, other);
            TestAssert.Equal("HudChat.gfx left as it is (not the stock file)", HudPracticePanel.Apply(folder));
            File.Delete(path);
            TestAssert.Equal("no DATA\\Menu\\HudChat.gfx", HudPracticePanel.Apply(folder));
        }
        finally { Directory.Delete(folder, recursive: true); }
    }
}

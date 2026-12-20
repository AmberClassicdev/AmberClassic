using System.Security.Cryptography;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (owner, 20 December 2026: "Retire le practice tool du build, totalement"): the 150 line no longer has the practice panel that
/// earlier builds put in the game client's chat movie, <c>DATA\Menu\HudChat.gfx</c>. Those builds kept the stock file beside it as
/// <c>HudChat.gfx.before-practice</c>; this puts it back, only when that copy is exactly the stock movie, and removes the copy. Nothing else
/// in the file is touched.
/// </summary>
internal static class HudChatRestore
{
    /// <summary>SHA-256 of the stock HudChat.gfx (the same file in 1.0.0.132 and 1.0.0.150).</summary>
    internal const string Stock = "E290C76AFFB1BED36449283EB8262CC60A3CF8F0BCB2D9E9022B256939B7C2DD";

    /// <summary>Brings <paramref name="gameRelease"/>'s chat movie back to the stock file; returns what it did, for the start's log.</summary>
    internal static string Apply(string gameRelease)
    {
        var path = Path.Combine(gameRelease, "DATA", "Menu", "HudChat.gfx");
        var backup = path + ".before-practice";
        if (!File.Exists(path)) return "no DATA\\Menu\\HudChat.gfx";
        if (Sha(File.ReadAllBytes(path)) == Stock)
        {
            if (File.Exists(backup) && Sha(File.ReadAllBytes(backup)) == Stock) File.Delete(backup);
            return "HudChat.gfx stock";
        }
        if (!File.Exists(backup)) return "HudChat.gfx left as it is (not the stock file, no stock copy)";
        if (Sha(File.ReadAllBytes(backup)) != Stock) return "HudChat.gfx left as it is (the kept copy is not the stock file)";
        File.Move(backup, path, overwrite: true);
        return "HudChat.gfx restored";
    }

    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
}

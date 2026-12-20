using System.Security.Cryptography;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (Amber Classic, owner's request of 20 December 2026: the practice tool leaves the build). From 18 to 20 December the player tool
/// changed the game client's chat movie, <c>DATA\Menu\HudChat.gfx</c>, to add the practice panel, and kept the stock file beside it as
/// <c>HudChat.gfx.before-practice</c>. Before each start the stock file is put back from that copy, and the copy is removed. Only a copy that is
/// exactly the stock 1.0.0.132 movie (<see cref="Stock"/>) is used; anything else is left as it is. It never stops a start.
/// </summary>
internal static class HudChatRestore
{
    /// <summary>SHA-256 of the stock 1.0.0.132 <c>DATA\Menu\HudChat.gfx</c>.</summary>
    internal const string Stock = "E290C76AFFB1BED36449283EB8262CC60A3CF8F0BCB2D9E9022B256939B7C2DD";
    internal const string BackupSuffix = ".before-practice";

    /// <summary>Puts <paramref name="gameRelease"/>'s stock chat movie back; returns what it did, for the start's log.</summary>
    internal static string Apply(string gameRelease)
    {
        try
        {
            var path = Path.Combine(gameRelease, "DATA", "Menu", "HudChat.gfx");
            var backup = path + BackupSuffix;
            if (!File.Exists(backup)) return "HudChat.gfx as it is";
            var stock = File.ReadAllBytes(backup);
            if (Convert.ToHexString(SHA256.HashData(stock)) != Stock) return "HudChat.gfx left as it is (its copy is not the stock file)";
            if (!File.Exists(path) || Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))) != Stock)
            {
                File.WriteAllBytes(path + ".restore", stock);
                File.Move(path + ".restore", path, overwrite: true);
                File.Delete(backup);
                return "HudChat.gfx restored";
            }
            File.Delete(backup);
            return "HudChat.gfx stock (copy removed)";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "HudChat.gfx left as it is (" + ex.GetType().Name + ")";
        }
    }
}

using System.Security.Cryptography;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL, as the old Twisted Treeline itself: its shop shows what the server sells there (MapItemRules). The game reads the denied items in
/// <c>LEVELS\Map4\Items.inibin</c>, which 1.0.0.150 left without the new Twisted Treeline's nine; Map1's file is the same list with them, so it
/// takes that place. Only the stock files are used, and Map4's is kept beside as <c>Items.inibin.before-list</c>.
/// </summary>
internal static class OldTreelineShop
{
    /// <summary>SHA-256 of the stock 1.0.0.150 LEVELS\Map4\Items.inibin.</summary>
    internal const string Stock = "57FF167278F9763376A764E52DE60259C7CED3B9A6AE8F2E89FDD28EFFC9EA6D";
    /// <summary>SHA-256 of the stock 1.0.0.150 LEVELS\Map1\Items.inibin.</summary>
    internal const string Map1 = "3D90D725A1B7F79DC55BB28B7921AD4DD20770AFDB95D414B013813BA917C412";

    /// <summary>Puts the list in <paramref name="gameRelease"/>; returns what it did, for the start's log.</summary>
    internal static string Apply(string gameRelease)
    {
        var path = Path.Combine(gameRelease, "LEVELS", "Map4", "Items.inibin");
        var source = Path.Combine(gameRelease, "LEVELS", "Map1", "Items.inibin");
        if (!File.Exists(path) || !File.Exists(source)) return "no Items.inibin of Map1 and Map4";
        var current = File.ReadAllBytes(path);
        if (Sha(current) == Map1) return "Map4 list ready";
        var list = File.ReadAllBytes(source);
        if (Sha(current) != Stock || Sha(list) != Map1) return "Map4 list left as it is (not the stock files)";
        File.WriteAllBytes(path + ".before-list", current);
        File.WriteAllBytes(path + ".list", list);
        File.Move(path + ".list", path, overwrite: true);
        return "Map4 list changed";
    }

    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
}

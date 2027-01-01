using System.Security.Cryptography;
using Amberline.AirCompanion;
using Amberline.Data;

namespace Amberline.Tests.Air;

/// <summary>NOT RETAIL: the old Twisted Treeline's shop list in the player's game (<see cref="OldTreelineShop"/>).</summary>
public static class OldTreelineShopChecks
{
    [Check("air.p150-old-treeline-shop-list")]
    public static void GivesMap4TheListOfMap1()
    {
        var paths = GameDataPaths.Default;
        var stock = File.ReadAllBytes(paths.Under("LEVELS", "Map4", "Items.inibin"));
        var map1 = File.ReadAllBytes(paths.Under("LEVELS", "Map1", "Items.inibin"));
        TestAssert.Equal(OldTreelineShop.Stock, Convert.ToHexString(SHA256.HashData(stock)), "the release's Map4 list");
        TestAssert.Equal(OldTreelineShop.Map1, Convert.ToHexString(SHA256.HashData(map1)), "the release's Map1 list");
        var folder = Path.Combine(Path.GetTempPath(), "old-treeline-shop-" + Guid.NewGuid().ToString("N"));
        try
        {
            var path = Path.Combine(Directory.CreateDirectory(Path.Combine(folder, "LEVELS", "Map4")).FullName, "Items.inibin");
            var source = Path.Combine(Directory.CreateDirectory(Path.Combine(folder, "LEVELS", "Map1")).FullName, "Items.inibin");
            File.WriteAllBytes(path, stock);
            TestAssert.Equal("no Items.inibin of Map1 and Map4", OldTreelineShop.Apply(folder));
            File.WriteAllBytes(source, [1, 2, 3]);
            TestAssert.Equal("Map4 list left as it is (not the stock files)", OldTreelineShop.Apply(folder));
            TestAssert.True(File.ReadAllBytes(path).AsSpan().SequenceEqual(stock), "the stock list stays");
            File.WriteAllBytes(source, map1);
            TestAssert.Equal("Map4 list changed", OldTreelineShop.Apply(folder));
            TestAssert.True(File.ReadAllBytes(path).AsSpan().SequenceEqual(map1), "Map4 has Map1's list");
            TestAssert.True(File.ReadAllBytes(path + ".before-list").AsSpan().SequenceEqual(stock), "the stock list is kept");
            TestAssert.False(File.Exists(path + ".list"), "no temporary file stays");
            TestAssert.Equal("Map4 list ready", OldTreelineShop.Apply(folder), "a second start changes nothing");
            File.WriteAllBytes(path, [4, 5, 6]);
            TestAssert.Equal("Map4 list left as it is (not the stock files)", OldTreelineShop.Apply(folder));
        }
        finally { Directory.Delete(folder, recursive: true); }
    }
}

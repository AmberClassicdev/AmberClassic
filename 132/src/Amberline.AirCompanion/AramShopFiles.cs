using System.Security.Cryptography;
using System.Text;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (Amber Classic, owner's request of 17 December 2026): ARAM games are played on the Basic Tutorial's map (LEVELS/Map3, the
/// game server's GameMaps.IsAram). The stock client's shop there lists only the tutorial's 21 items, all of them unpurchasable
/// (Map3/Constants.var it_UseExplicitItemInclusion = 1 and Map3/Items.inibin), so before each start the player tool gives the client the
/// Summoner's Rift shop on that map: the flag set to 0 (the rest of the file byte for byte) and Summoner's Rift's own Items.inibin. A file is
/// only ever changed from the stock 1.0.0.132 bytes, which its SHA-256 proves; anything else (already changed, another release) is left as it
/// is. It never stops a start: the caller logs a failure and plays on. The Basic Tutorial grants its own items, so it plays as before.
/// </summary>
internal static class AramShopFiles
{
    private const string StockConstants = "3920196A456B04AC8992CA70C6C790991819B378E590ECB902FEC1928AB73F2C";
    private const string StockItems = "E9B82F2F1C58C74986D2D291D71C1B487B503E768B5F4E71161C5011ACAA59D7";
    internal const string ShopConstants = "5BCEF05C05BA65E57BE2A817EBDA91DC3B27CB6DDFD1BB8C4E0E517FBDD6DB0F";
    internal const string ShopItems = "7DAFF96DEEA4E53760ACBC85168E88CC21018ED003B568E9E1E835D5D3035F57";
    private static readonly byte[] Explicit = Encoding.ASCII.GetBytes("it_UseExplicitItemInclusion             =           1 ;");
    private static readonly byte[] Open = Encoding.ASCII.GetBytes("it_UseExplicitItemInclusion             =           0 ;");

    /// <summary>LEVELS/Map1/Items.inibin of 1.0.0.132 (252 bytes, SHA-256 <see cref="ShopItems"/>).</summary>
    internal static readonly byte[] RiftItems = Convert.FromBase64String("Ag8ACBAjAAqKUi8LilIvDIpSLw2KUi8OilIvD4pSLxGKUi8SilIvpvhZL6f4WS+o+FkvqfhZL6r4WS+r+Fkveuf0lXvn9JV85/SVfef0lX7n9JV/5/SVgOf0lYHn9JWC5/SVg+f0lXX3v85297/Od/e/znj3v85597/Oeve/znv3v85897/Offe/zrT3wM6198DOJgQnBGcMaAxpDGsMbQxuDHAMcQxyDHMM/wclBAMMBwQFBMELEwzXC+YLHgzpAxMECQQOBA0E+gMODBIEGwQSBCEEBAQDBAMACYpSLxCKUi9+97/OAAAFAAoAMTA2MAAzMTgwADMwMTAA");

    /// <summary>
    /// Brings the two files of <paramref name="gameRelease"/> (the folder of League of Legends.exe) to the ARAM shop; returns what it did,
    /// for the start's log.
    /// </summary>
    internal static string Apply(string gameRelease)
    {
        var map = Path.Combine(gameRelease, "LEVELS", "Map3");
        if (!Directory.Exists(map)) return "no LEVELS\\Map3";
        var constants = Path.Combine(map, "Constants.var");
        var items = Path.Combine(map, "Items.inibin");
        return $"Constants.var {Patch(constants, StockConstants, ShopConstants, Opened)}, Items.inibin {Patch(items, StockItems, ShopItems, _ => RiftItems)}";
    }

    private static byte[] Opened(byte[] stock)
    {
        var at = stock.AsSpan().IndexOf(Explicit);
        if (at < 0) throw new InvalidDataException("the shop flag is not where the stock file has it");
        var copy = (byte[])stock.Clone();
        Open.CopyTo(copy, at);
        return copy;
    }

    private static string Patch(string path, string stock, string wanted, Func<byte[], byte[]> change)
    {
        if (!File.Exists(path)) return "missing";
        var bytes = File.ReadAllBytes(path);
        var sha = Convert.ToHexString(SHA256.HashData(bytes));
        if (sha == wanted) return "ready";
        if (sha != stock) return "left as it is (not the stock file)";
        var next = change(bytes);
        if (Convert.ToHexString(SHA256.HashData(next)) != wanted) throw new InvalidDataException($"{Path.GetFileName(path)}: the change did not give the expected file");
        var temporary = path + ".aram";
        File.WriteAllBytes(temporary, next);
        File.Move(temporary, path, overwrite: true);
        return "changed";
    }
}

using System.IO.Compression;
using Amberline.AirCompanion;

namespace Amberline.Tests.Air;

/// <summary>NOT RETAIL (owner's request of 23 December 2026: bots can be added in any custom game): the add-bot button of AIR 1.70's custom lobby on
/// every map (AirLobbyBots). The Platform's side is server.air-bot-lobby-by-hand-on-every-map.</summary>
public static class AirLobbyBotsChecks
{
    [Check("air.lobby-bots-leave-an-unknown-file-alone")]
    public static void AnUnknownFileIsLeft()
    {
        var root = NewRoot();
        try
        {
            TestAssert.True(AirLobbyBots.Apply(root).Contains("no ", StringComparison.Ordinal), "no file: nothing to do");
            var path = Path.Combine(root, AirLobbyBots.FileName);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "not a flash file");
            var before = File.ReadAllBytes(path);
            TestAssert.True(AirLobbyBots.Apply(root).Contains("left as it is", StringComparison.Ordinal), "an unreadable file is left");
            TestAssert.Equal(before, File.ReadAllBytes(path), "byte for byte");
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    /// <summary>With AIR_CLIENT_ROOT set to a stock 1.70 client: one call of the unpacked file changes, once, and nothing else in the copy.</summary>
    [Check("air.lobby-bots-in-the-stock-client")]
    public static void StockClient()
    {
        var air = Environment.GetEnvironmentVariable("AIR_CLIENT_ROOT");
        if (string.IsNullOrEmpty(air) || !File.Exists(Path.Combine(air, AirLobbyBots.FileName))) return;
        var root = NewRoot();
        try
        {
            var path = Path.Combine(root, AirLobbyBots.FileName);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.Copy(Path.Combine(air, AirLobbyBots.FileName), path);
            var stock = Inflate(File.ReadAllBytes(path));
            TestAssert.Equal("add-bot button on every custom map: changed", AirLobbyBots.Apply(root), "the stock file changes");
            var written = File.ReadAllBytes(path);
            var changed = Inflate(written);
            TestAssert.Equal(stock.Length, changed.Length, "the same length");
            var different = Enumerable.Range(0, stock.Length).Where(i => stock[i] != changed[i]).ToArray();
            // The third of the four replaced bytes, 02, is the same before and after.
            var at = different[0];
            TestAssert.Equal($"{at},{at + 1},{at + 3}", string.Join(",", different), "only the call changes");
            TestAssert.Equal("46980200", Convert.ToHexString(stock.AsSpan(at, 4)), "callproperty canAddBotsToMap, 0 arguments");
            TestAssert.Equal("29260202", Convert.ToHexString(changed.AsSpan(at, 4)), "pop, pushtrue, nop, nop");
            TestAssert.Equal("add-bot button on every custom map: ready", AirLobbyBots.Apply(root), "a second start changes nothing");
            TestAssert.Equal(written, File.ReadAllBytes(path), "byte for byte");
            TestAssert.Equal(1, Directory.GetFiles(root, "*", SearchOption.AllDirectories).Length, "no temporary file is left");
            TestAssert.False(CompanionLine.AirFiles.Any(file => file.Name.EndsWith("ClientLibGame.dat", StringComparison.OrdinalIgnoreCase)),
                "the changed file's size does not tell a whole AIR copy, or every start would copy AIR again");
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    private static byte[] Inflate(byte[] swf)
    {
        using var zlib = new ZLibStream(new MemoryStream(swf, 8, swf.Length - 8), CompressionMode.Decompress);
        using var body = new MemoryStream();
        zlib.CopyTo(body);
        return body.ToArray();
    }

    private static string NewRoot() => Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "amber-lobby-bots-" + Guid.NewGuid().ToString("N"))).FullName;
}

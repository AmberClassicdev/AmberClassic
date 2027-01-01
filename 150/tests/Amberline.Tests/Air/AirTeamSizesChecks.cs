using System.IO.Compression;
using Amberline.AirCompanion;

namespace Amberline.Tests.Air;

/// <summary>NOT RETAIL (owner's request of 1 January 2027: more than three players a team on the Twisted Treeline): the team sizes of AIR 1.70's custom
/// game window (AirTeamSizes). server.air-bot-lobby-by-hand-on-every-map fills and starts a ten-seat game on every map.</summary>
public static class AirTeamSizesChecks
{
    [Check("air.team-sizes-leave-an-unknown-file-alone")]
    public static void AnUnknownFileIsLeft()
    {
        var root = NewRoot();
        try
        {
            TestAssert.True(AirTeamSizes.Apply(root).Contains("no ", StringComparison.Ordinal), "no file: nothing to do");
            var path = Path.Combine(root, AirTeamSizes.FileName);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "not a flash file");
            var before = File.ReadAllBytes(path);
            TestAssert.True(AirTeamSizes.Apply(root).Contains("left as it is", StringComparison.Ordinal), "an unreadable file is left");
            TestAssert.Equal(before, File.ReadAllBytes(path), "byte for byte");
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    /// <summary>With AIR_CLIENT_ROOT set to a stock 1.70 client: the two tests change, once, nothing else does, and the add-bot change lives next to them
    /// whichever comes first.</summary>
    [Check("air.team-sizes-in-the-stock-client")]
    public static void StockClient()
    {
        var air = Environment.GetEnvironmentVariable("AIR_CLIENT_ROOT");
        if (string.IsNullOrEmpty(air) || !File.Exists(Path.Combine(air, AirTeamSizes.FileName))) return;
        var (root, other) = (NewRoot(), NewRoot());
        try
        {
            foreach (var folder in new[] { root, other })
            {
                Directory.CreateDirectory(Path.Combine(folder, "lib"));
                File.Copy(Path.Combine(air, AirTeamSizes.FileName), Path.Combine(folder, AirTeamSizes.FileName));
            }
            var path = Path.Combine(root, AirTeamSizes.FileName);
            var stock = Inflate(File.ReadAllBytes(path));
            TestAssert.Equal("five a team on every custom map: changed", AirTeamSizes.Apply(root), "the stock file changes");
            var written = File.ReadAllBytes(path);
            var changed = Inflate(written);
            TestAssert.Equal(stock.Length, changed.Length, "the same length");
            var expected = (byte[])stock.Clone();
            foreach (var change in AirTeamSizes.Changes)
            {
                var at = expected.AsSpan().IndexOf(change.Stock);
                TestAssert.True(at > 0, "the stock method is there");
                change.With.CopyTo(expected, at + change.At);
            }
            TestAssert.Equal(Convert.ToHexString(expected), Convert.ToHexString(changed), "only the two tests change");
            TestAssert.Equal("five a team on every custom map: ready", AirTeamSizes.Apply(root), "a second start changes nothing");
            TestAssert.Equal(written, File.ReadAllBytes(path), "byte for byte");

            TestAssert.Equal("add-bot button on every custom map: changed", AirLobbyBots.Apply(root), "the add-bot change after it");
            AirLobbyBots.Apply(other);
            TestAssert.Equal("five a team on every custom map: changed", AirTeamSizes.Apply(other), "and before it, as in a copy an earlier player tool changed");
            TestAssert.Equal(Convert.ToHexString(Inflate(File.ReadAllBytes(path))),
                Convert.ToHexString(Inflate(File.ReadAllBytes(Path.Combine(other, AirTeamSizes.FileName)))), "the same file in either order");
            TestAssert.Equal("five a team on every custom map: ready", AirTeamSizes.Apply(root), "the add-bot change keeps the sizes");
        }
        finally { Directory.Delete(root, recursive: true); Directory.Delete(other, recursive: true); }
    }

    private static byte[] Inflate(byte[] swf)
    {
        using var zlib = new ZLibStream(new MemoryStream(swf, 8, swf.Length - 8), CompressionMode.Decompress);
        using var body = new MemoryStream();
        zlib.CopyTo(body);
        return body.ToArray();
    }

    private static string NewRoot() => Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "amber-team-sizes-" + Guid.NewGuid().ToString("N"))).FullName;
}

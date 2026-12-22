using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Amberline.AirCompanion;
using Amberline.Platform;

namespace Amberline.Tests.Air;

/// <summary>
/// NOT RETAIL (owner's request of 22 December 2026): the two files' worth of client that Summoner's Rift in autumn and in winter need, the map folders
/// (RiftScenePack for a player, RiftScenesDownload for a host) and the names and map 6 in AIR (AirRiftMaps).
/// </summary>
public static class RiftScenePackChecks
{
    [Check("air.rift-scene-pack-unpacks-whole-maps-and-keeps-a-foreign-folder")]
    public static void Unpacks()
    {
        var root = NewRoot();
        try
        {
            var game = Path.Combine(root, "game");
            Directory.CreateDirectory(Path.Combine(game, "LEVELS", "Map1"));
            Write(Path.Combine(game, "LEVELS", "Map2", "mine.txt"), "mine");
            var zip = Zip(root, "pack.zip", ("LEVELS/Map2/a.txt", "2"), ("LEVELS/Map2/Scene/b.txt", "2b"), ("LEVELS/Map2/" + RiftScenePack.Marker, RiftScenePack.Version),
                ("LEVELS/Map6/a.txt", "6"), ("LEVELS/Map6/" + RiftScenePack.Marker, RiftScenePack.Version));
            TestAssert.False(RiftScenePack.Installed(game), "a Map2 without the marker is not the pack's");
            RiftScenePack.Unpack(zip, game);
            TestAssert.True(RiftScenePack.Installed(game), "both maps are in place");
            TestAssert.Equal("2b", File.ReadAllText(Path.Combine(game, "LEVELS", "Map2", "Scene", "b.txt")), "with their files");
            TestAssert.False(File.Exists(Path.Combine(game, "LEVELS", "Map2", "mine.txt")), "nothing is mixed in");
            TestAssert.Equal("mine", File.ReadAllText(Path.Combine(game, "LEVELS-before-amber", "Map2", "mine.txt")), "the folder that was there is kept");
            RiftScenePack.Unpack(zip, game);
            TestAssert.Equal("Map2", string.Join(",", Directory.GetDirectories(Path.Combine(game, "LEVELS-before-amber")).Select(Path.GetFileName)),
                "the pack's own folder is replaced, not kept");

            // A pack with another path, or with one map only, changes nothing.
            var marker = Path.Combine(game, "LEVELS", "Map6", "a.txt");
            foreach (var bad in new[]
                     {
                         Zip(root, "other.zip", ("LEVELS/Map1/a.txt", "x")), Zip(root, "up.zip", ("LEVELS/Map2/../../../x.txt", "x")),
                         Zip(root, "half.zip", ("LEVELS/Map2/" + RiftScenePack.Marker, "2")),
                     })
                TestAssert.Throws<InvalidDataException>(() => RiftScenePack.Unpack(bad, game), Path.GetFileName(bad) + " is refused");
            TestAssert.True(RiftScenePack.Installed(game) && File.ReadAllText(marker) == "6", "and the installed maps stay");
            TestAssert.False(Directory.Exists(Path.Combine(game, ".amber-maps-staging")), "no staging folder is left");
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [Check("air.rift-scene-pack-host-fetches-the-pinned-zip-only")]
    public static void HostFetches()
    {
        var root = NewRoot();
        try
        {
            var game = Path.Combine(root, "game");
            Directory.CreateDirectory(Path.Combine(game, "LEVELS"));
            var zip = Zip(root, "pack.zip", ("LEVELS/Map2/" + RiftScenePack.Marker, RiftScenePack.Version), ("LEVELS/Map6/" + RiftScenePack.Marker, RiftScenePack.Version));
            var lines = new List<string>();
            TestAssert.False(RiftScenesDownload.EnsureAsync(game, lines.Add, new Uri(zip)).GetAwaiter().GetResult(), "a zip that is not the pinned one is refused");
            TestAssert.False(Directory.Exists(Path.Combine(game, "LEVELS", "Map2")), "and leaves nothing");
            var sha = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(zip)));
            TestAssert.True(RiftScenesDownload.EnsureAsync(game, lines.Add, new Uri(zip), sha).GetAwaiter().GetResult(), "the pinned zip is installed: " + string.Join(" | ", lines));
            TestAssert.True(RiftScenePack.Installed(game), "both maps are in place");
            var said = lines.Count;
            TestAssert.True(RiftScenesDownload.EnsureAsync(game, lines.Add, new Uri(Path.Combine(root, "none.zip"))).GetAwaiter().GetResult(), "a second start fetches nothing");
            TestAssert.Equal(said, lines.Count, "and says nothing");
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [Check("air.rift-map-names-leave-an-unknown-file-alone")]
    public static void AnUnknownFileIsLeft()
    {
        var root = NewRoot();
        try
        {
            var bundle = Path.Combine(root, "assets", "locale", "resources-en_US.swf");
            Write(bundle, "not a flash file");
            var before = File.ReadAllBytes(bundle);
            TestAssert.Equal("autumn and winter maps: 0 files changed, 0 ready, 1 left as they are", AirRiftMaps.Apply(root), "an unreadable bundle is left");
            TestAssert.Equal(before, File.ReadAllBytes(bundle), "byte for byte");
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    /// <summary>With AIR_CLIENT_ROOT set to a stock 1.70 client: each locale bundle gets both names, AirGeneratedContent.swf its map 6, once.</summary>
    [Check("air.rift-map-names-in-the-stock-client")]
    public static void StockClient()
    {
        var air = Environment.GetEnvironmentVariable("AIR_CLIENT_ROOT");
        if (string.IsNullOrEmpty(air) || !File.Exists(Path.Combine(air, "assets", "swfs", "AirGeneratedContent.swf"))) return;
        var root = NewRoot();
        try
        {
            var names = AirRiftMaps.Names.Where(entry => File.Exists(Path.Combine(air, "assets", "locale", $"resources-{entry.Locale}.swf"))).ToArray();
            var files = names.Select(entry => Path.Combine("assets", "locale", $"resources-{entry.Locale}.swf")).Append(Path.Combine("assets", "swfs", "AirGeneratedContent.swf")).ToArray();
            foreach (var file in files)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root, file))!);
                File.Copy(Path.Combine(air, file), Path.Combine(root, file));
            }
            TestAssert.Equal($"autumn and winter maps: {files.Length} files changed, 0 ready, 0 left as they are", AirRiftMaps.Apply(root), "every stock file changes");
            TestAssert.Equal($"autumn and winter maps: 0 files changed, {files.Length} ready, 0 left as they are", AirRiftMaps.Apply(root), "a second start changes nothing");
            foreach (var (locale, autumn, winter) in names)
            {
                var text = Encoding.UTF8.GetString(Inflate(File.ReadAllBytes(Path.Combine(root, "assets", "locale", $"resources-{locale}.swf"))));
                foreach (var expected in new[] { "map_displayname_2", "map_displayname_6", autumn, winter })
                    TestAssert.True(text.Contains(expected, StringComparison.Ordinal), $"{locale} has \"{expected}\"");
            }

            // The host reads its champions from this same file.
            var content = Path.Combine("assets", "swfs", "AirGeneratedContent.swf");
            TestAssert.Equal(Champions(Path.Combine(air, content)), Champions(Path.Combine(root, content)), "the champion rows read the same after the change");
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    private static string Champions(string swf) => System.Text.Json.JsonSerializer.Serialize(Amberline.Data.AirChampionData.Read(swf));

    private static byte[] Inflate(byte[] swf)
    {
        using var zlib = new ZLibStream(new MemoryStream(swf, 8, swf.Length - 8), CompressionMode.Decompress);
        using var body = new MemoryStream();
        zlib.CopyTo(body);
        return body.ToArray();
    }

    private static string Zip(string root, string name, params (string Path, string Text)[] entries)
    {
        var path = Path.Combine(root, name);
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (var (entry, text) in entries)
        {
            using var writer = new StreamWriter(archive.CreateEntry(entry).Open());
            writer.Write(text);
        }
        return path;
    }

    private static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private static string NewRoot() => Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "amber-rift-scenes-" + Guid.NewGuid().ToString("N"))).FullName;
}

using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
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

    /// <summary>
    /// The host's share reuses a file's SHA-256 while its size and last write time are unchanged: a newer pack whose zip has the same dates and a file of the
    /// same size must be hashed again, or every player's download of that file fails (pack 2's amber-rift.txt, 23 December 2026). The share is told when the
    /// maps land while it runs (<c>HostFileShare.FilesChanged</c>), and lists what it then serves.
    /// </summary>
    [Check("air.rift-scene-pack-a-newer-pack-is-hashed-again-by-the-share")]
    public static void NewerPackIsHashedAgain()
    {
        var root = NewRoot();
        HostModeChecks.Home? home = null;
        try
        {
            var game = Path.Combine(root, "game");
            Directory.CreateDirectory(Path.Combine(game, "LEVELS"));
            Write(Path.Combine(game, "League of Legends.exe"), "game");
            Write(Path.Combine(game, "DATA", "a.txt"), "data");
            var stamp = new DateTimeOffset(2012, 10, 25, 0, 0, 0, TimeSpan.Zero);
            string Pack(string name, string text)
            {
                var path = Zip(root, name, RiftScenePack.Maps.SelectMany(map => new[] { ($"LEVELS/{map}/a.txt", text), ($"LEVELS/{map}/{RiftScenePack.Marker}", text) }).ToArray());
                using var archive = ZipFile.Open(path, ZipArchiveMode.Update);
                foreach (var entry in archive.Entries) entry.LastWriteTime = stamp;
                return path;
            }
            var marker = Path.Combine(game, "LEVELS", "Map2", RiftScenePack.Marker);
            RiftScenePack.Unpack(Pack("one.zip", "1"), game);
            var first = File.GetLastWriteTimeUtc(marker);
            HostFileShare? share = null;
            if (OperatingSystem.IsWindows()) // only Windows shares files
            {
                home = HostModeChecks.Home.Create("league-rift-share", at => HostFolderChecks.Pins(game, Path.Combine(at, "air")));
                share = new HostFileShare(home.Loop, game, home.Air, home.RemotePort, on: true, launcher: null);
                ListMatches(share, game);
            }
            Thread.Sleep(20);
            RiftScenePack.Unpack(Pack("two.zip", "2"), game);
            TestAssert.True(File.GetLastWriteTimeUtc(marker) > first, "the newer pack's file has a newer time");
            if (share is null) return;
            typeof(HostFileShare).GetMethod("FilesChanged", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(share, null);
            ListMatches(share, game);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
            if (home is not null) Directory.Delete(home.Root, recursive: true);
        }
    }

    /// <summary>The share's list (the Platform's internals are not visible here) has the hash of each game file as it is on disk now.</summary>
    private static void ListMatches(HostFileShare share, string game)
    {
        static object? Get(object from, string name) => from.GetType().GetProperty(name)!.GetValue(from);
        var built = typeof(HostFileShare).GetField("_built", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(share)!;
        var shared = Get(Get(built, "Result")!, "Result")!; // the build's task, then what it made
        TestAssert.Equal(null, (string?)Get(shared, "Problem"), "the game is shared");
        using var list = JsonDocument.Parse((byte[])Get(shared, "Manifest")!);
        var listed = 0;
        foreach (var file in list.RootElement.GetProperty("files").EnumerateArray())
        {
            var path = file.GetProperty("path").GetString()!;
            if (!path.StartsWith(HostFileShare.GameRoot + "/", StringComparison.Ordinal)) continue;
            listed++;
            TestAssert.Equal(RetailClients.Sha256(Path.Combine(game, path[(HostFileShare.GameRoot.Length + 1)..])), file.GetProperty("sha256").GetString(),
                path + " has the hash of the file that is served");
        }
        TestAssert.Equal(6, listed, "every game file is listed");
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

    /// <summary>A player's download: a server without the pack and a Cancel both leave the game as it was, and the next try continues the part and installs.</summary>
    [Check("air.rift-scene-pack-player-download-missing-cancelled-then-whole")]
    public static void PlayerFetches()
    {
        var root = NewRoot();
        using var server = new TcpListener(IPAddress.Loopback, 0);
        try
        {
            var game = Path.Combine(root, "game");
            var work = Path.Combine(root, "work");
            Directory.CreateDirectory(Path.Combine(game, "LEVELS", "Map1"));
            // Big enough to be stopped half way: the first answer sends one half and then waits.
            var filler = Convert.ToHexString(RandomNumberGenerator.GetBytes(200_000));
            var zip = File.ReadAllBytes(Zip(root, "pack.zip", ("LEVELS/Map2/a.txt", filler), ("LEVELS/Map2/" + RiftScenePack.Marker, RiftScenePack.Version),
                ("LEVELS/Map6/" + RiftScenePack.Marker, RiftScenePack.Version)));
            var half = zip.Length / 2;
            server.Start();
            var source = new ClientBundleDownload.Source(new Uri($"http://127.0.0.1:{((IPEndPoint)server.LocalEndpoint).Port}/maps.zip"), zip.Length,
                Convert.ToHexString(SHA256.HashData(zip)), 1_000_000, "the Autumn and Winter maps");
            var lines = new List<string>();
            var steps = new Steps();
            bool Fetch(CancellationToken cancel) => RiftScenePack.EnsureAsync(game, work, steps, cancel, lines.Add, source).GetAwaiter().GetResult();

            var answer = Answer(server, "404 Not Found", "", []);
            TestAssert.False(Fetch(default), "a server without the pack");
            answer.GetAwaiter().GetResult().Dispose();
            TestAssert.True(lines[^1].Contains("404", StringComparison.Ordinal), "the log says why: " + lines[^1]);
            Untouched("after the refusal");

            using (var stop = new CancellationTokenSource())
            {
                answer = Answer(server, "200 OK", $"Content-Length: {zip.Length}\r\n", zip[..half]);
                _ = answer.ContinueWith(_ => stop.CancelAfter(1000), TaskScheduler.Default);
                TestAssert.False(Fetch(stop.Token), "a Cancel half way");
                answer.GetAwaiter().GetResult().Dispose();
            }
            Untouched("after the Cancel");
            var have = new FileInfo(Path.Combine(work, "maps.zip.part")).Length;
            TestAssert.True(have > 0 && have <= half, $"the part is kept: {have} of {zip.Length}");

            answer = Answer(server, "206 Partial Content", $"Content-Range: bytes {have}-{zip.Length - 1}/{zip.Length}\r\nContent-Length: {zip.Length - have}\r\n", zip[(int)have..]);
            TestAssert.True(Fetch(default), "the next try: " + string.Join(" | ", lines));
            answer.GetAwaiter().GetResult().Dispose();
            TestAssert.True(RiftScenePack.Installed(game), "both maps are in place");
            TestAssert.Equal(filler, File.ReadAllText(Path.Combine(game, "LEVELS", "Map2", "a.txt")), "whole");
            TestAssert.Equal(0, Directory.GetFiles(work).Length, "the zip is gone once used");
            TestAssert.True(steps.All.Any(text => text.StartsWith("Downloading the Autumn and Winter maps from 127.0.0.1: ", StringComparison.Ordinal)),
                "the bar names the maps: " + string.Join(" | ", steps.All.Distinct()));

            void Untouched(string when)
            {
                TestAssert.Equal("Map1", string.Join(",", Directory.GetDirectories(Path.Combine(game, "LEVELS")).Select(Path.GetFileName)), "no map folder " + when);
                TestAssert.False(Directory.Exists(Path.Combine(game, ".amber-maps-staging")), "no staging folder " + when);
            }
        }
        finally
        {
            server.Stop();
            Directory.Delete(root, recursive: true);
        }
    }

    private sealed class Steps : IProgress<InstallProgress>
    {
        public List<string> All { get; } = [];

        public void Report(InstallProgress value) => All.Add(value.Text);
    }

    /// <summary>Answers the next request with a status, its headers and these bytes; the connection stays open until the caller disposes it.</summary>
    private static async Task<TcpClient> Answer(TcpListener server, string status, string headers, byte[] body)
    {
        var client = await server.AcceptTcpClientAsync();
        var stream = client.GetStream();
        var asked = new StringBuilder();
        for (var buffer = new byte[4096]; !asked.ToString().Contains("\r\n\r\n", StringComparison.Ordinal);)
        {
            var read = await stream.ReadAsync(buffer);
            if (read == 0) break;
            asked.Append(Encoding.ASCII.GetString(buffer, 0, read));
        }
        await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\n{headers}{(body.Length == 0 ? "Content-Length: 0\r\n" : "")}\r\n"));
        await stream.WriteAsync(body);
        return client;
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
            TestAssert.Equal("autumn, winter and old Treeline maps: 0 files changed, 0 ready, 1 left as they are", AirRiftMaps.Apply(root), "an unreadable bundle is left");
            TestAssert.Equal(before, File.ReadAllBytes(bundle), "byte for byte");
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    /// <summary>With AIR_CLIENT_ROOT set to a stock 1.70 client: each locale bundle gets both names and the old
    /// Treeline's, AirGeneratedContent.swf its map 6, once. A bundle an earlier player tool changed gets the old Treeline's name alone.</summary>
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
            TestAssert.Equal($"autumn, winter and old Treeline maps: {files.Length} files changed, 0 ready, 0 left as they are", AirRiftMaps.Apply(root), "every stock file changes");
            TestAssert.Equal($"autumn, winter and old Treeline maps: 0 files changed, {files.Length} ready, 0 left as they are", AirRiftMaps.Apply(root), "a second start changes nothing");
            foreach (var (locale, autumn, winter) in names)
            {
                var text = Encoding.UTF8.GetString(Inflate(File.ReadAllBytes(Path.Combine(root, "assets", "locale", $"resources-{locale}.swf"))));
                foreach (var expected in new[] { "map_displayname_2", "map_displayname_6", autumn, winter })
                    TestAssert.True(text.Contains(expected, StringComparison.Ordinal), $"{locale} has \"{expected}\"");

                var bundle = Path.Combine("assets", "locale", $"resources-{locale}.swf");
                var stock = File.ReadAllBytes(Path.Combine(air, bundle));
                var format = AirRiftMaps.OldTreelineNames.Single(entry => entry.Locale == locale).Name;
                var before = Pairs(AirRiftMaps.WithNames(stock, autumn, winter).File!);
                var after = Pairs(File.ReadAllBytes(Path.Combine(root, bundle)));
                TestAssert.Equal(before.Count, after.Count, $"{locale} has the same names and descriptions as before the old Treeline's step");
                foreach (var (key, value) in before)
                    TestAssert.Equal(key == "map_displayname_4" ? format.Replace("{0}", value) : value, after[key], $"{locale}: {key}");
                TestAssert.Equal("changed", AirRiftMaps.WithOldTreeline(AirRiftMaps.WithNames(stock, autumn, winter).File!, format).State, $"{locale}: a bundle changed before takes the step");
            }

            // The host reads its champions from this same file.
            var content = Path.Combine("assets", "swfs", "AirGeneratedContent.swf");
            TestAssert.Equal(Champions(Path.Combine(air, content)), Champions(Path.Combine(root, content)), "the champion rows read the same after the change");
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    /// <summary>The map bundle's texts, each key with the string its pair names.</summary>
    private static Dictionary<string, string> Pairs(byte[] swf)
    {
        var abc = SwfAbc.Holding(swf, "map_displayname_4")!;
        var key = abc.IndexOf("map_displayname_4");
        foreach (var body in abc.Bodies)
        {
            var at = body.CodeStart + 2; // getlocal0, pushscope
            var texts = new List<int>();
            while (at < body.CodeEnd && abc.Abc[at] == 0x2C) { at++; texts.Add(SwfAbc.ReadU30(abc.Abc, ref at)); }
            if (!texts.Where((_, index) => index % 2 == 0).Contains(key)) continue;
            return texts.Chunk(2).ToDictionary(pair => abc.Strings[pair[0]], pair => abc.Strings[pair[1]]);
        }
        throw new InvalidDataException("no map bundle");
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

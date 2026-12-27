using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Amberline.Network.Spectator;
using Amberline.Platform;

namespace Amberline.Tests.Air;

/// <summary>
/// Batch 846 (spectating S1): the spectator grid on a free loopback port (never 8088), asked the way the stock client asks (one
/// <c>GET ... HTTP/1.0</c> per connection, read until the server closes), on a fake clock. The exact JSON of each line is pinned by its own
/// <c>server.spectate-grid-json-shapes</c>.
/// </summary>
public static class SpectatorGridChecks
{
    public static readonly DateTimeOffset Start = new(2026, 11, 17, 12, 0, 0, TimeSpan.Zero);

    [Check("server.spectate-grid-serves-the-delayed-stream")]
    public static void ServesTheDelayedStream() => ServesTheDelayedStreamAsync().GetAwaiter().GetResult();

    private static async Task ServesTheDelayedStreamAsync()
    {
        var root = Directory.CreateTempSubdirectory("league-spectate-grid-").FullName;
        var clock = new Clock(Start);
        try
        {
            var folder = Path.Combine(root, SpectatorRecording.FolderName);
            await using var grid = new SpectatorGrid(new IPEndPoint(IPAddress.Loopback, 0), clock, TextWriter.Null);
            TestAssert.Equal(0, grid.ListeningPort, "no port before the first game");
            TestAssert.True(grid.Add(42, folder), "the first game binds");
            var port = grid.ListeningPort;
            TestAssert.True(port > 0 && port != SpectatorGrid.Port, "a free port, never 8088: " + port);
            // Batch 853: a registered game goes to nobody until the Platform sets the access rule (server.spectate-tunnel-serves-only-spectators).
            TestAssert.True((await GetAsync(port, Meta(42))).Head.StartsWith("HTTP/1.0 403 Forbidden\r\n", StringComparison.Ordinal), "no rule: refused");
            grid.MayWatch = (_, _) => true;

            // Registered before the recorder wrote anything: 200 with no chunk, polled again in a second.
            var meta = await JsonAsync(port, Meta(42));
            TestAssert.Equal(42, meta.GetProperty("gameKey").GetProperty("gameId").GetInt32(), "gameKey.gameId");
            TestAssert.False(meta.GetProperty("gameEnded").GetBoolean(), "gameEnded");
            TestAssert.True(meta.GetProperty("chunkTimeInterval").GetInt64() is > 2 * 3600 * 1000 and < int.MaxValue / 180, "the client never gives up downloading, and 90 minutes of chunks fit its arithmetic");
            var recording = new SpectatorRecording(folder, SpectatorChunk.NewChunkKey(), clock);
            recording.AppendStartup([Packet()]);
            var (head, body) = await GetAsync(port, Chunk(42, 1));
            TestAssert.True(head.StartsWith("HTTP/1.0 200 OK\r\n", StringComparison.Ordinal), head);
            TestAssert.True(head.Contains("\r\nContent-Type: application/octet-stream", StringComparison.Ordinal), head);
            TestAssert.Equal(Convert.ToHexString(File.ReadAllBytes(SpectatorRecording.ChunkPath(folder, 1))), Convert.ToHexString(body), "the chunk file as is");

            // Five chunks of the match closed (4 s, then 30 s each: 0:04, 0:34, 1:04, 1:34, 2:04), ids 2 to 6.
            var played = 0;
            void Close(int seconds) { clock.Now = Start.AddSeconds(played += seconds); recording.AppendGame([Packet()], TimeSpan.FromSeconds(seconds)); }
            foreach (var seconds in new[] { 4, 30, 30, 30, 30 }) Close(seconds);
            async Task<(int Chunk, long Since, int End)> Last(long number)
            {
                var info = await JsonAsync(port, $"/observer-mode/rest/consumer/getLastChunkInfo/NA1/42/{number}/token");
                return (info.GetProperty("chunkId").GetInt32(), info.GetProperty("availableSince").GetInt64(), info.GetProperty("endGameChunkId").GetInt32());
            }
            // While the client loads it is offered the chunk before the newest (it ends at 1:34) and no later one.
            meta = await JsonAsync(port, Meta(42));
            var lag = meta.GetProperty("clientAddedLag").GetInt64();
            TestAssert.Equal((5, 30_000L, 0), await Last(lag), "the chunk before the newest");
            // Live as the client reckons it: that chunk's start + availableSince - the lag, and up to 1.1 s that pass between two questions.
            TestAssert.True(94_000 - lag is > 85_000 and < 91_000, $"the client joins shortly before 1:34 ({94_000 - lag} ms)");
            Close(30);
            TestAssert.Equal((5, 30_000L, 0), await Last(lag), "no more while it loads, whatever closes");
            // It says 0 from the moment it winds the match forward: the rest comes a moment later, or it would wind on.
            TestAssert.Equal(5, (await Last(0)).Chunk, "it winds");
            clock.Now += TimeSpan.FromSeconds(2.5);
            TestAssert.Equal(5, (await Last(0)).Chunk, "still winding");
            clock.Now += TimeSpan.FromSeconds(1);
            TestAssert.Equal((7, 30_000L, 0), await Last(0), "then all there is");
            TestAssert.Equal(5, (await JsonAsync(port, Meta(42))).GetProperty("lastChunkId").GetInt32() - 1, "a client that starts now joins later");

            // The match's start as the one keyframe, once the recorder wrote it: without one the client crashes when its viewer goes back in time.
            TestAssert.Equal(0, meta.GetProperty("lastKeyFrameId").GetInt32(), "a stream without a keyframe names none");
            byte[] start = [1, 2, 3];
            File.WriteAllBytes(SpectatorRecorder.KeyframePath(folder), start);
            meta = await JsonAsync(port, Meta(42));
            var chunkInfo = await JsonAsync(port, "/observer-mode/rest/consumer/getLastChunkInfo/NA1/42/0/token");
            TestAssert.Equal((1, 1, 2), (meta.GetProperty("lastKeyFrameId").GetInt32(), chunkInfo.GetProperty("keyFrameId").GetInt32(),
                chunkInfo.GetProperty("nextChunkId").GetInt32()), "keyframe 1, and the match's first chunk after it");
            TestAssert.Equal(Convert.ToHexString(start), Convert.ToHexString((await GetAsync(port, "/observer-mode/rest/consumer/getKeyFrame/NA1/42/1/token")).Body), "the keyframe as is");

            // The end: the last chunk ends the game once it is offered.
            clock.Now = Start.AddSeconds(played);
            Close(10);
            recording.End();
            lag = (await JsonAsync(port, Meta(42))).GetProperty("clientAddedLag").GetInt64();
            TestAssert.Equal((7, 30_000L, 0), await Last(lag), "not told before it is offered");
            await Last(0);
            clock.Now += TimeSpan.FromSeconds(10);
            TestAssert.Equal((8, meta.GetProperty("chunkTimeInterval").GetInt64(), 8), await Last(0), "the end");
            clock.Now = Start.AddSeconds(played);
            // One of the first spectators: the first game chunk is short, and the match starts at 0:00.
            var second42 = Path.Combine(root, "second");
            TestAssert.True(grid.Add(44, second42));
            var early = new SpectatorRecording(second42, SpectatorChunk.NewChunkKey(), clock);
            early.AppendStartup([Packet()]);
            early.AppendGame([Packet()], TimeSpan.FromSeconds(4));
            early.AppendGame([Packet()], TimeSpan.FromSeconds(30));
            meta = await JsonAsync(port, Meta(44));
            TestAssert.Equal((2, 5500L), (meta.GetProperty("lastChunkId").GetInt32(), meta.GetProperty("clientAddedLag").GetInt64()), "live is 1.5 s before 0:00");

            // The client's own first question, and its metadata question with the number it adds.
            var (versionHead, version) = await GetAsync(port, "/observer-mode/rest/consumer/version");
            TestAssert.True(versionHead.StartsWith("HTTP/1.0 200 OK\r\n", StringComparison.Ordinal), versionHead);
            TestAssert.Equal("1.80.35", Encoding.ASCII.GetString(version));

            // Anything else is 404 (400 for what is not a GET); the platform id, <n> and token segments are not read.
            foreach (var path in new[] { Meta(43), Chunk(42, 0), Chunk(42, 9), "/observer-mode/rest/consumer/getKeyFrame/NA1/42/2/token",
                         "/observer-mode/rest/consumer/getGameMetaData/NA1/42", "/observer-mode/rest/consumer/getGameDataChunk/NA1/42/x/token",
                         "/observer-mode/rest/consumer/getGameMetaData/NA1/-42/token", "/observer-mode/rest/consumer/nothing/NA1/42/1/token", "/" })
                TestAssert.True((await GetAsync(port, path)).Head.StartsWith("HTTP/1.0 404 Not Found\r\n", StringComparison.Ordinal), path);
            TestAssert.Equal(200, (await JsonStatusAsync(port, "/observer-mode/rest/consumer/getLastChunkInfo/EUW1/42/-5/anything")), "other segments");
            TestAssert.True((await RawAsync(port, "POST / HTTP/1.0\r\n\r\n")).StartsWith("HTTP/1.0 400 ", StringComparison.Ordinal), "only GET");

            // Retention: five minutes after the last chunk was published, the folder goes and the game is no longer served.
            clock.Now = Start.AddSeconds(played) + SpectatorGrid.Delay + SpectatorGrid.Retention - TimeSpan.FromMilliseconds(1);
            grid.Sweep();
            TestAssert.True(Directory.Exists(folder), "kept until then");
            clock.Now = Start.AddSeconds(played) + SpectatorGrid.Delay + SpectatorGrid.Retention;
            grid.Sweep();
            TestAssert.False(Directory.Exists(folder), "deleted");
            TestAssert.True((await GetAsync(port, Meta(42))).Head.StartsWith("HTTP/1.0 404 ", StringComparison.Ordinal), "and forgotten");

            // The fixed port: while one grid holds it, another one's Add says no (one log line) and binds nothing.
            var log = new StringWriter();
            await using var second = new SpectatorGrid(new IPEndPoint(IPAddress.Loopback, port), clock, log);
            TestAssert.False(second.Add(7, folder), "the port is taken");
            TestAssert.Equal(0, second.ListeningPort);
            TestAssert.True(log.ToString().StartsWith("Spectator grid: 127.0.0.1:" + port + " is not free", StringComparison.Ordinal), log.ToString());
            TestAssert.Throws<ArgumentException>(() => new SpectatorGrid(new IPEndPoint(IPAddress.Any, 0)), "loopback only");
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [Check("server.spectate-grid-deletes-leftovers")]
    public static void DeletesLeftovers()
    {
        var games = Directory.CreateTempSubdirectory("league-spectate-leftovers-").FullName;
        try
        {
            foreach (var game in new[] { "a", "b" })
            {
                Directory.CreateDirectory(Path.Combine(games, game, SpectatorRecording.FolderName));
                File.WriteAllText(Path.Combine(games, game, SpectatorRecording.FolderName, "chunk-1.bin"), "x");
                File.WriteAllText(Path.Combine(games, game, "game.json"), "{}");
                Directory.CreateDirectory(Path.Combine(games, game, "logs"));
            }
            Directory.CreateDirectory(Path.Combine(games, "c"));
            SpectatorGrid.DeleteLeftovers(games);
            foreach (var game in new[] { "a", "b" })
            {
                TestAssert.False(Directory.Exists(Path.Combine(games, game, SpectatorRecording.FolderName)), game + "'s stream");
                TestAssert.True(File.Exists(Path.Combine(games, game, "game.json")) && Directory.Exists(Path.Combine(games, game, "logs")),
                    game + "'s record and logs stay (result recovery reads them)");
            }
            TestAssert.True(Directory.Exists(Path.Combine(games, "c")), "a game without a stream");
            SpectatorGrid.DeleteLeftovers(Path.Combine(games, "missing"));
        }
        finally { Directory.Delete(games, recursive: true); }
    }

    public static string Meta(long gameId) => $"/observer-mode/rest/consumer/getGameMetaData/NA1/{gameId}/-4147172905600123722/token";

    public static string ChunkInfo(long gameId) => $"/observer-mode/rest/consumer/getLastChunkInfo/NA1/{gameId}/30000/token";

    public static string Chunk(long gameId, int id) => $"/observer-mode/rest/consumer/getGameDataChunk/NA1/{gameId}/{id}/token";

    public static SpectatorPacket Packet() => new(0, 1, [0x57, 0, 0, 0, 0, 1, 2]);

    /// <summary>The client's request, read until the server closes; the head and body split at the empty line.</summary>
    public static async Task<(string Head, byte[] Body)> GetAsync(int port, string path)
    {
        var text = await RawAsync(port, $"GET {path} HTTP/1.0\r\nHost: 127.0.0.1:{port}\r\n\r\n");
        var split = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        TestAssert.True(split > 0, "an empty line ends the head: " + text);
        var head = text[..split];
        var body = Encoding.Latin1.GetBytes(text[(split + 4)..]);
        TestAssert.True(head.Contains($"\r\nContent-Length: {body.Length}\r\n", StringComparison.Ordinal) && head.Contains("\r\nConnection: close", StringComparison.Ordinal),
            "the length and the close: " + head);
        return (head, body);
    }

    /// <summary>The body of a 200 answer as text (the JSON exactly as sent).</summary>
    public static async Task<string> TextAsync(int port, string path)
    {
        var (head, body) = await GetAsync(port, path);
        TestAssert.True(head.StartsWith("HTTP/1.0 200 OK\r\n", StringComparison.Ordinal) && head.Contains("\r\nContent-Type: application/json\r\n", StringComparison.Ordinal),
            path + ": " + head);
        return Encoding.UTF8.GetString(body);
    }

    private static async Task<JsonElement> JsonAsync(int port, string path) => JsonDocument.Parse(await TextAsync(port, path)).RootElement;

    private static async Task<int> JsonStatusAsync(int port, string path) => int.Parse((await GetAsync(port, path)).Head.Split(' ')[1]);

    /// <summary>One request on a new connection; the whole answer (bytes as Latin-1 characters), which ends with the server closing within 10 s.</summary>
    private static async Task<string> RawAsync(int port, string request)
    {
        using var client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, port);
        var stream = client.GetStream();
        await stream.WriteAsync(Encoding.ASCII.GetBytes(request));
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var answer = new MemoryStream();
        await stream.CopyToAsync(answer, timeout.Token);
        return Encoding.Latin1.GetString(answer.ToArray());
    }

    public sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}

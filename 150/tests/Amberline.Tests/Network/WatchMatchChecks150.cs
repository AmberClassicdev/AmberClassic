using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Amberline.Core;
using Amberline.Network.Sessions;
using Amberline.Network.Spectator;
using Amberline.Tools.Diagnostics;

namespace Amberline.Tests.Network;

/// <summary>
/// What a 1.0.0.150 client started as a spectator is given (<see cref="WatchMatch"/>): the stream in its own packet numbers with the loading
/// screen's cards and every hero's gold, and the service's answers that make it start the match at 0:00 while the rest is still played.
/// </summary>
public static class WatchMatchChecks150
{
    [Check("network.spectate-150-stream")]
    public static void Stream150()
    {
        var root = Directory.CreateTempSubdirectory("league-watch-stream-").FullName;
        try
        {
            var key = SpectatorChunk.NewChunkKey();
            var folder = Path.Combine(root, SpectatorRecording.FolderName);
            MatchRuntime? live = null;
            // The match is cut short, and with it the chunk being filled: what the heroes had earned is read when the last whole one is written.
            var lastWhole = SpectatorRecording.ChunkPath(folder, 7);
            Dictionary<uint, double>? told = null;
            HeadlessMatch.Run(new HeadlessMatchOptions(927, Path.Combine(root, "match"), 2.65)
            {
                SpectatorStream = folder, SpectatorKey = key, SpectatorWire150 = true, OnStep = runtime =>
                {
                    live = runtime;
                    if (told is null && File.Exists(lastWhole)) told = runtime.World.Heroes().ToDictionary(hero => hero.NetId, hero => hero.MatchStatistics.GoldEarned);
                },
            });
            var written = SpectatorRecording.Read(folder).Chunks;
            TestAssert.Equal(7, written.Count, "a start-up chunk and six of the match");
            TestAssert.True(Math.Abs(written[1].DurationMs - SpectatorFeed.FirstChunk.TotalMilliseconds) < 100, $"the first one of the match is short ({written[1].DurationMs} ms)");
            TestAssert.True(Math.Abs(written[2].DurationMs - 30_000) < 100, $"the others are not ({written[2].DurationMs} ms)");
            var chunkKey = Encoding.ASCII.GetBytes(key);
            var stream = SpectatorRecording.Read(folder).Chunks.SelectMany(chunk => SpectatorChunkChecks.Client.Unpack(
                SpectatorChunkChecks.Client.Open(File.ReadAllBytes(SpectatorRecording.ChunkPath(folder, chunk.Id)), chunkKey))).ToArray();
            var heroes = live!.World.Heroes().ToDictionary(hero => hero.NetId);
            TestAssert.Equal(10, heroes.Count, "ten heroes");

            // The loading screen's ten cards: the roster, each seat's champion and name, then its registry entry (channel 0) and load.
            foreach (var (channel, opcode, count) in new[] { (6, 0x67, 1), (6, 0x65, 10), (6, 0x66, 10), (0, 0x00, 10), (4, 0x92, 10) })
                TestAssert.Equal(count, stream.Count(packet => packet.Channel == channel && packet.Packet[0] == opcode), $"channel {channel}, 0x{opcode:X2}");

            var earned = heroes.Keys.ToDictionary(id => id, _ => new List<float>());
            var purses = new HashSet<uint>();
            var blocks = 0;
            foreach (var packet in stream)
            {
                var bytes = packet.Packet.AsSpan();
                if (packet.Channel != 3) continue;
                if (bytes[0] == 0xE1)
                {
                    TestAssert.Equal(13, bytes.Length, "0xE1's length");
                    earned[BinaryPrimitives.ReadUInt32LittleEndian(bytes[5..])].Add(BinaryPrimitives.ReadSingleLittleEndian(bytes[9..]));
                }
                // [0xC1][u32 0][sync u32][units u8 = 1][sets u8][unit u32]: 1.0.0.150's replication block.
                else if (bytes[0] == 0xC1 && bytes.Length > 15)
                {
                    blocks++;
                    if ((bytes[10] & 1) != 0) purses.Add(BinaryPrimitives.ReadUInt32LittleEndian(bytes[11..]));
                }
            }
            TestAssert.True(blocks > 100, $"replication blocks in the 1.0.0.150 client's numbers ({blocks})");
            foreach (var (id, hero) in heroes)
            {
                TestAssert.True(purses.Contains(id), $"{hero.Name}'s CLIENT_ONLY fields (its gold) reach the spectator");
                TestAssert.Equal(475f, earned[id][0], $"{hero.Name}'s starting purse is told first");
                TestAssert.True(Math.Abs(earned[id].Sum() - told![id]) < 1, $"{hero.Name} earned {told[id]}, the stream tells {earned[id].Sum()}");
            }
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [Check("tools.watch-feed-starts-the-match-at-zero")]
    public static void FeedStartsTheMatchAtZero()
    {
        var root = Directory.CreateTempSubdirectory("league-watch-feed-").FullName;
        try
        {
            var recording = new SpectatorRecording(root, SpectatorChunk.NewChunkKey());
            SpectatorPacket[] packets = [new(0f, 3, new byte[13])];
            recording.AppendStartup(packets);
            int port;
            using (var free = new TcpListener(IPAddress.Loopback, 0)) { free.Start(); port = ((IPEndPoint)free.LocalEndpoint).Port; }
            using (var feed = new SpectatorFeed(root, 77, port, finished: false))
            {
                using var http = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri($"http://127.0.0.1:{port}/observer-mode/rest/consumer/") };
                JsonElement Get(string path) => JsonDocument.Parse(http.GetStringAsync(path).GetAwaiter().GetResult()).RootElement;
                (int Chunk, long Since, int End) Last(long number)
                {
                    var last = Get($"getLastChunkInfo/BOTS/77/{number}/token");
                    TestAssert.Equal(2, last.GetProperty("startGameChunkId").GetInt32(), "the first game chunk");
                    return (last.GetProperty("chunkId").GetInt32(), last.GetProperty("availableSince").GetInt64(), last.GetProperty("endGameChunkId").GetInt32());
                }
                TestAssert.Equal(TimeSpan.Zero, feed.Computed, "nothing to watch yet");
                recording.AppendGame(packets, SpectatorFeed.FirstChunk);
                recording.AppendGame(packets, TimeSpan.FromSeconds(30));
                recording.AppendGame(packets, TimeSpan.FromSeconds(30));
                TestAssert.Equal(TimeSpan.FromSeconds(64), feed.Computed, "the start-up chunk is no part of the match");
                var data = Get("getGameMetaData/BOTS/77/1/token");
                TestAssert.Equal(1, data.GetProperty("endStartupChunkId").GetInt32(), "one start-up chunk");
                TestAssert.True(data.GetProperty("chunkTimeInterval").GetInt64() is > 2 * 3600 * 1000 and < int.MaxValue / 180, "the client never gives up downloading, and 90 minutes of chunks fit its arithmetic");
                // Live as the client reckons it: the newest chunk's start (0 for the first game chunk) + availableSince + what passes between two questions - the lag.
                var lag = data.GetProperty("clientAddedLag").GetInt64();
                var loading = Last(lag);
                TestAssert.Equal(2, loading.Chunk, "while the client loads, only the first game chunk is offered");
                TestAssert.True(loading.Since - lag is < -1100 and > -2000, $"and live is just before 0:00, so the match starts there ({loading.Since - lag} ms)");
                TestAssert.Equal(2, Last(0).Chunk, "the client says that it winds the match forward: not yet");
                Thread.Sleep(1200);
                TestAssert.Equal((4, 30_000L, 0), Last(0), "then all that is computed is offered, and the match goes on");
                recording.AppendGame(packets, TimeSpan.FromSeconds(12));
                TestAssert.Equal((5, 12_000L, 0), Last(0), "and each chunk as it comes");
                recording.End();
                feed.Finished = true;
                TestAssert.Equal((5, data.GetProperty("chunkTimeInterval").GetInt64(), 5), Last(0), "the last one ends the game");
                TestAssert.Equal(File.ReadAllBytes(SpectatorRecording.ChunkPath(root, 2)), http.GetByteArrayAsync("getGameDataChunk/BOTS/77/2/token").GetAwaiter().GetResult(), "a chunk as recorded");
                HttpStatusCode Status(HttpMethod method, string path) { using var answer = http.Send(new HttpRequestMessage(method, path)); return answer.StatusCode; }
                TestAssert.Equal(HttpStatusCode.OK, Status(HttpMethod.Post, "end/BOTS/77/1/token"), "the client leaves");
                TestAssert.Equal(HttpStatusCode.NotFound, Status(HttpMethod.Get, "getGameDataChunk/BOTS/77/6/token"), "no chunk past the end");
                TestAssert.Equal(HttpStatusCode.NotFound, Status(HttpMethod.Get, "getGameMetaData/BOTS/78/1/token"), "no other match");
                lag = Get("getGameMetaData/BOTS/77/1/token").GetProperty("clientAddedLag").GetInt64();
                TestAssert.Equal(2, Last(lag).Chunk, "a second client starts at 0:00 too");
            }
            // 0:50 lies in the third game chunk (0:34 to 1:04).
            var (longest, start) = (TimeSpan.FromMinutes(45), TimeSpan.FromSeconds(34));
            TestAssert.True(WatchMatch.IsAhead(start, 2, TimeSpan.Zero, longest), "computed at twice real speed: the game opens at once");
            TestAssert.True(!WatchMatch.IsAhead(start, 1, TimeSpan.Zero, longest), "computed at real speed: not yet");
            TestAssert.True(WatchMatch.IsAhead(longest / 2, 1, TimeSpan.Zero, longest), "but with half the match in hand");
            using var late = new SpectatorFeed(root, 77, port, TimeSpan.FromSeconds(50));
            JsonElement Answer(string path) => JsonDocument.Parse(late.Answer("/observer-mode/rest/consumer/" + path).Body!).RootElement;
            var from = Answer("getGameMetaData/BOTS/77/1/token").GetProperty("clientAddedLag").GetInt64();
            var newest = Answer($"getLastChunkInfo/BOTS/77/{from}/token");
            TestAssert.Equal(4, newest.GetProperty("chunkId").GetInt32(), "--from: the chunk that holds it is offered");
            TestAssert.True(34_000 + newest.GetProperty("availableSince").GetInt64() - from is > 48_000 and < 48_900, "and live is just before it");
        }
        finally { Directory.Delete(root, recursive: true); }
    }
}

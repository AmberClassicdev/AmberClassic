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
/// screen's cards and every hero's gold, and the service's answers that make it start the match at 0:00.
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
            HeadlessMatch.Run(new HeadlessMatchOptions(927, Path.Combine(root, "match"), 2.5)
            {
                SpectatorStream = folder, SpectatorKey = key, SpectatorWire150 = true, OnStep = runtime => live = runtime,
            });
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
                TestAssert.True(Math.Abs(earned[id].Sum() - hero.MatchStatistics.GoldEarned) < 1, $"{hero.Name} earned {hero.MatchStatistics.GoldEarned}, the stream tells {earned[id].Sum()}");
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
            recording.AppendGame(packets, TimeSpan.FromSeconds(30));
            recording.AppendGame(packets, TimeSpan.FromSeconds(12));
            recording.End();
            int port;
            using (var free = new TcpListener(IPAddress.Loopback, 0)) { free.Start(); port = ((IPEndPoint)free.LocalEndpoint).Port; }
            using (new SpectatorFeed(root, 77, port))
            {
                using var http = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri($"http://127.0.0.1:{port}/observer-mode/rest/consumer/") };
                JsonElement Get(string path) => JsonDocument.Parse(http.GetStringAsync(path).GetAwaiter().GetResult()).RootElement;
                var data = Get("getGameMetaData/BOTS/77/1/token");
                TestAssert.Equal(42_000L, data.GetProperty("clientAddedLag").GetInt64(), "live, the newest chunk's end, less the whole match is 0:00");
                TestAssert.Equal(1, data.GetProperty("endStartupChunkId").GetInt32(), "one start-up chunk");
                var last = Get("getLastChunkInfo/BOTS/77/0/token");
                TestAssert.Equal(3, last.GetProperty("chunkId").GetInt32(), "every chunk is offered at once");
                TestAssert.Equal(3, last.GetProperty("endGameChunkId").GetInt32(), "and the last one ends the game");
                TestAssert.Equal(2, last.GetProperty("startGameChunkId").GetInt32(), "the first game chunk");
                TestAssert.Equal(File.ReadAllBytes(SpectatorRecording.ChunkPath(root, 2)), http.GetByteArrayAsync("getGameDataChunk/BOTS/77/2/token").GetAwaiter().GetResult(), "a chunk as recorded");
                HttpStatusCode Status(HttpMethod method, string path) { using var answer = http.Send(new HttpRequestMessage(method, path)); return answer.StatusCode; }
                TestAssert.Equal(HttpStatusCode.OK, Status(HttpMethod.Post, "end/BOTS/77/1/token"), "the client leaves");
                TestAssert.Equal(HttpStatusCode.NotFound, Status(HttpMethod.Get, "getGameDataChunk/BOTS/77/4/token"), "no chunk past the end");
                TestAssert.Equal(HttpStatusCode.NotFound, Status(HttpMethod.Get, "getGameMetaData/BOTS/78/1/token"), "no other match");
            }
            using var late = new SpectatorFeed(root, 77, port, TimeSpan.FromSeconds(20));
            var (_, body) = late.Answer("/observer-mode/rest/consumer/getGameMetaData/BOTS/77/1/token");
            TestAssert.Equal(22_000L, JsonDocument.Parse(body!).RootElement.GetProperty("clientAddedLag").GetInt64(), "--from starts the match later");
        }
        finally { Directory.Delete(root, recursive: true); }
    }
}

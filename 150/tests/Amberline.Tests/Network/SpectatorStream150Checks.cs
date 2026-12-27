using System.Buffers.Binary;
using System.Text;
using Amberline.Network.Sessions;
using Amberline.Network.Spectator;
using Amberline.Tools.Diagnostics;

namespace Amberline.Tests.Network;

/// <summary>
/// 1.0.0.150 line: the spectator stream holds the packets as the 1.0.0.150 client reads them (Patch150Wire), with what Riot's stream of
/// October 2012 has and a player's connection has not: the loading screen's cards for every seat and every hero's gold.
/// </summary>
public static class SpectatorStream150Checks
{
    [Check("network.spectate-150-client-packets")]
    public static void ClientPackets()
    {
        var root = Directory.CreateTempSubdirectory("league-spectate-150-").FullName;
        try
        {
            var key = SpectatorChunk.NewChunkKey();
            var folder = Path.Combine(root, SpectatorRecording.FolderName);
            MatchRuntime? live = null;
            HeadlessMatch.Run(new HeadlessMatchOptions(927, Path.Combine(root, "match"), 1.65)
            {
                SpectatorStream = folder, SpectatorKey = key, SpectatorWire150 = true, OnStep = runtime => live = runtime,
            });
            var chunks = SpectatorRecording.Read(folder).Chunks;
            TestAssert.True(chunks is [{ Startup: true }, { DurationMs: > 3900 and < 4100 }, { DurationMs: > 29_900 and < 30_100 }, ..], "a start-up chunk, a short one, then half a minute each");
            var stream = chunks.SelectMany(chunk => SpectatorChunkChecks.Client.Unpack(SpectatorChunkChecks.Client.Open(
                File.ReadAllBytes(SpectatorRecording.ChunkPath(folder, chunk.Id)), Encoding.ASCII.GetBytes(key)))).ToArray();
            // The roster, each seat's champion and name, its registry entry and its load, in the 1.0.0.150 client's numbers.
            foreach (var (channel, opcode, count) in new[] { (6, 0x67, 1), (6, 0x65, 10), (6, 0x66, 10), (0, 0x00, 10), (4, 0x92, 10) })
                TestAssert.Equal(count, stream.Count(packet => packet.Channel == channel && packet.Packet[0] == opcode), $"channel {channel}, 0x{opcode:X2}");
            // The keyframe is the start-up from StartSpawn (0x5F) on, without the loading screen.
            var keyframe = SpectatorChunkChecks.Client.Unpack(SpectatorChunkChecks.Client.Open(
                File.ReadAllBytes(SpectatorRecorder.KeyframePath(folder)), Encoding.ASCII.GetBytes(key)));
            var startup = SpectatorChunkChecks.Client.Unpack(SpectatorChunkChecks.Client.Open(
                File.ReadAllBytes(SpectatorRecording.ChunkPath(folder, 1)), Encoding.ASCII.GetBytes(key)));
            TestAssert.True(keyframe[0] is { Time: 0f, Channel: 3, Packet: [0x5F, ..] } && keyframe.All(packet => packet.Channel == 3), "StartSpawn first");
            TestAssert.Equal(1, keyframe.Count(packet => packet.Packet[0] == 0x59), "StartGame");
            TestAssert.Equal(string.Join('\n', startup.Skip(startup.Count - keyframe.Count).Select(packet => Convert.ToHexString(packet.Packet))),
                string.Join('\n', keyframe.Select(packet => Convert.ToHexString(packet.Packet))), "the end of the start-up chunk");
            var purses = stream.Where(packet => packet.Channel == 3 && packet.Packet[0] == 0xE1)
                .GroupBy(packet => BinaryPrimitives.ReadUInt32LittleEndian(packet.Packet.AsSpan(5)))
                .ToDictionary(told => told.Key, told => BinaryPrimitives.ReadSingleLittleEndian(told.First().Packet.AsSpan(9)));
            foreach (var hero in live!.World.Heroes())
                TestAssert.Equal(475f, purses[hero.NetId], $"{hero.Name}'s starting purse is told first");
            // [0xC1][u32 0][sync u32][units u8 = 1][sets u8][unit u32]: 1.0.0.150's replication block, with every hero's own fields.
            var owned = stream.Where(packet => packet.Channel == 3 && packet.Packet[0] == 0xC1 && packet.Packet.Length > 15 && (packet.Packet[10] & 1) != 0)
                .Select(packet => BinaryPrimitives.ReadUInt32LittleEndian(packet.Packet.AsSpan(11))).ToHashSet();
            TestAssert.True(live.World.Heroes().All(hero => owned.Contains(hero.NetId)), "every hero's gold reaches the spectator");
        }
        finally { Directory.Delete(root, recursive: true); }
    }
}

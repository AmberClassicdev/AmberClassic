using System.Net;
using Amberline.Network.Spectator;
using Amberline.Platform;

namespace Amberline.Tests.Air;

/// <summary>
/// Batch 846: the spectator grid's JSON exactly as the 1.0.0.132 client gets it: the 1.0.0.126 fields plus keyFrameTimeInterval (132
/// The client) and startGameChunkId; getLastKeyFrameInfo is the same on both lines.
/// </summary>
public static class SpectatorGridLineChecks
{
    [Check("server.spectate-grid-json-shapes")]
    public static void JsonShapes() => JsonShapesAsync().GetAwaiter().GetResult();

    private static async Task JsonShapesAsync()
    {
        var root = Directory.CreateTempSubdirectory("league-spectate-json-").FullName;
        var clock = new SpectatorGridChecks.Clock(SpectatorGridChecks.Start);
        try
        {
            var folder = Path.Combine(root, SpectatorRecording.FolderName);
            await using var grid = new SpectatorGrid(new IPEndPoint(IPAddress.Loopback, 0), clock, TextWriter.Null) { MayWatch = (_, _) => true };
            TestAssert.True(grid.Add(42, folder));
            var port = grid.ListeningPort;
            var recording = new SpectatorRecording(folder, SpectatorChunk.NewChunkKey(), clock);
            recording.AppendStartup([SpectatorGridChecks.Packet()]);
            clock.Now = SpectatorGridChecks.Start.AddSeconds(1);
            TestAssert.Equal("""{"gameKey":{"gameId":42},"gameEnded":false,"chunkTimeInterval":30000,"keyFrameTimeInterval":60000}""",
                await SpectatorGridChecks.TextAsync(port, SpectatorGridChecks.Meta(42)), "getGameMetaData");
            TestAssert.Equal("""{"chunkId":1,"duration":0,"availableSince":1000,"nextAvailableChunk":29000,"endGameChunkId":0,"startGameChunkId":2}""",
                await SpectatorGridChecks.TextAsync(port, SpectatorGridChecks.ChunkInfo(42)), "getLastChunkInfo");
            TestAssert.Equal("""{"chunkId":0,"nextChunkId":2,"availableSince":0,"endStartupChunkId":1}""",
                await SpectatorGridChecks.TextAsync(port, SpectatorGridChecks.KeyFrameInfo(42)), "getLastKeyFrameInfo");

            clock.Now = SpectatorGridChecks.Start.AddSeconds(30);
            recording.AppendGame([SpectatorGridChecks.Packet()], TimeSpan.FromSeconds(30));
            recording.End();
            // Amber Classic (owner, 18 December 2026): no spectator delay on 132, so the end chunk is out once closed (with the old three
            // minutes, nextAvailableChunk above was 209000 and the end came at +210 s).
            clock.Now = SpectatorGridChecks.Start.AddSeconds(30);
            TestAssert.Equal("""{"gameKey":{"gameId":42},"gameEnded":true,"chunkTimeInterval":30000,"keyFrameTimeInterval":60000}""",
                await SpectatorGridChecks.TextAsync(port, SpectatorGridChecks.Meta(42)), "getGameMetaData at the end");
            TestAssert.Equal("""{"chunkId":2,"duration":30000,"availableSince":0,"nextAvailableChunk":0,"endGameChunkId":2,"startGameChunkId":2}""",
                await SpectatorGridChecks.TextAsync(port, SpectatorGridChecks.ChunkInfo(42)), "getLastChunkInfo at the end");
        }
        finally { Directory.Delete(root, recursive: true); }
    }
}

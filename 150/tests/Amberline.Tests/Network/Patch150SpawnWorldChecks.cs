using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Tests.Network;

/// <summary>
/// Patch 150, the packets that create the world at the start of a match, each against the reader of the 1.0.0.150 client:
/// SpawnMinion 0x7A (case 0x824c1f), CreateNeutral 0x60 (case 0x823bb2), CreateTurret 0x9A, StartSpawn 0x5F (case 0x82408d),
/// WorldSendGameNumber 0x8F (case 0x825cda), MoveCameraToPoint 0x24 (case 0x827074) and, on the Crystal Scar, UpdateLevelProp 0xCE
/// (case 0x8251ca), CapturePointEvent 0xCF (case 0x825088), CapturePointValue 0xD0 (case 0x825614) and RespawnPointCommand 0xD2
/// (case 0x825707 -> 0x89c440).
/// </summary>
public static class Patch150SpawnWorldChecks
{
    private static byte[] Wire(PlaintextPacket packet) => Patch150Wire.ToClient(packet.Channel, packet.Plaintext.Span, new Patch150Units())!;

    [Check("protocol.150-spawn-minion-layout")]
    public static void SpawnMinionIsLaidOutAsTheClientReadsIt()
    {
        var packet = SpawnPackets.SpawnMinion(new SpawnMinionSnapshot(0x40010000, 0x40, new Position2(919.0, 1721.0), 200,
            "Red_Minion_Basic", "Red_Minion_Wizard", IgnoreCollision: true, SkinId: 3, VisibilitySize: 1.5f), 109.7);
        var wire = Wire(packet);
        TestAssert.Equal(168, wire.Length);
        TestAssert.Equal((byte)0x7A, wire[0]);
        TestAssert.Equal(0x40010000u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(5)), "net id at 5");
        TestAssert.Equal((byte)0x40, wire[9], "node at 9");
        TestAssert.Equal(919.0f, BinaryPrimitives.ReadSingleLittleEndian(wire.AsSpan(0xA)), "position at 0xA");
        TestAssert.Equal(1721.0f, BinaryPrimitives.ReadSingleLittleEndian(wire.AsSpan(0x12)));
        TestAssert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(0x16)), "skin id at 0x16");
        // 0x824c3d: bits 0-8 the team, bit 9 ignore collision; bit 13 always set by Riot's server (1 860 of 1 860 spawns in 150/replays).
        TestAssert.Equal((ushort)(200 | 1 << 9 | 1 << 13), BinaryPrimitives.ReadUInt16LittleEndian(wire.AsSpan(0x1E)), "team and flags at 0x1E");
        TestAssert.Equal(0x40010000u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(1)), "sender id = the unit (Riot 150), not 0 as in 132");
        TestAssert.Equal(0x02000000u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(0x20)), "0x02000000 at 0x20 on every Riot 150 spawn");
        TestAssert.Equal(1.5f, BinaryPrimitives.ReadSingleLittleEndian(wire.AsSpan(0x24)), "visibility size at 0x24 (0x824d0e)");
        TestAssert.Equal((byte)'R', wire[0x28], "name at 0x28");
        TestAssert.Equal("Red_Minion_Wizard", System.Text.Encoding.ASCII.GetString(wire, 0x68, 17), "skin at 0x68");
    }

    [Check("protocol.150-start-of-match-sizes")]
    public static void TheStartOfMatchPacketsHaveTheSizeTheClientReads()
    {
        var start = Wire(SpawnPackets.StartSpawn(2, 3));
        TestAssert.Equal(7, start.Length);
        TestAssert.Equal((byte)0x5F, start[0]);
        TestAssert.Equal((byte)2, start[5], "0x82409f");
        TestAssert.Equal((byte)3, start[6], "0x8240bd");

        var turret = Wire(SpawnPackets.CreateTurret(0x40000040, 0x40, "Turret_T1_C_01_A"));
        TestAssert.Equal(79, turret.Length, "Riot's 150 server sent the 132's 79 bytes; 0x823eac reads to the name");
        TestAssert.Equal((byte)0x9A, turret[0]);
        TestAssert.Equal((byte)'T', turret[0xA], "name at 0xA");
    }

    [Check("protocol.150-world-send-game-number")]
    public static void TheGameNumberCarriesThePlayersNameAsRiotsDid()
    {
        // Case 0x825cda: game id u64 @5, platform char[32] @0xD, summoner name char[128] @0x2D; Riot's 150 server sent 173 bytes with the
        // recording player's own name (LoLReplay replays of October 2012).
        var wire = Wire(LoadingPackets.WorldSendGameNumber(42, "Teemo Fan"));
        TestAssert.Equal(173, wire.Length);
        TestAssert.Equal((byte)0x8F, wire[0]);
        TestAssert.Equal(42ul, BinaryPrimitives.ReadUInt64LittleEndian(wire.AsSpan(5)), "game id @5");
        TestAssert.Equal((byte)0, wire[0xD], "no platform");
        TestAssert.Equal("Teemo Fan", System.Text.Encoding.ASCII.GetString(wire, 0x2D, 9), "name @0x2D");
        TestAssert.Equal((byte)0, wire[0x2D + 9]);
        TestAssert.Equal(14, LoadingPackets.WorldSendGameNumber(42).Plaintext.Length, "the 132 packet without a name is unchanged");
        TestAssert.Equal(173, Wire(LoadingPackets.WorldSendGameNumber(42)).Length);
    }

    [Check("protocol.150-show-health-bar")]
    public static void ShowHealthBarHasRiotsSevenBytes()
    {
        // 0x815700: bit 0 of @5 shows the bar; the type @6 and the net id @7 are read only with bit 1, which the server never sets.
        var wire = Wire(CombatPackets.ShowHealthBar(0x40000010, true));
        TestAssert.Equal(7, wire.Length);
        TestAssert.Equal((byte)0xCB, wire[0]);
        TestAssert.Equal((byte)1, wire[5]);
    }

    [Check("protocol.150-respawn-point-create")]
    public static void CreatingARespawnPointCarriesThePositionTheClientReads()
    {
        var wire = Wire(DominionPackets.CreateRespawnPoint(3, 0x40030000));
        TestAssert.Equal(27, wire.Length, "0x89c4ab reads three floats at 0xF (0x967b10)");
        TestAssert.Equal((byte)0xD2, wire[0]);
        TestAssert.Equal((byte)0, wire[5], "command");
        TestAssert.Equal((byte)3, wire[6], "index");
        TestAssert.Equal(0x40030000u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(7)));
        TestAssert.True(wire.AsSpan(11).IndexOfAnyExcept((byte)0) < 0, "no position source: zero");

        var state = Wire(DominionPackets.SetRespawnPointState(0x40030000, 1));
        TestAssert.Equal(15, state.Length, "command 1 (0x89c47d) reads the u8 at 6 and the net id at 0xB");
        TestAssert.Equal(0x40030000u, BinaryPrimitives.ReadUInt32LittleEndian(state.AsSpan(0xB)));
    }

    [Check("protocol.150-capture-point-packets")]
    public static void TheCapturePointPacketsKeepTheOffsetsTheClientReads()
    {
        var animation = Wire(LevelPropPackets.Animation(0xFF02251F, "Raised_Idle", 1.0f, 2.0f, 0x204));
        TestAssert.Equal(89, animation.Length);
        TestAssert.Equal((byte)0xCE, animation[0]);
        TestAssert.Equal(1.0f, BinaryPrimitives.ReadSingleLittleEndian(animation.AsSpan(0x45)), "0x90ea07");
        TestAssert.Equal(2.0f, BinaryPrimitives.ReadSingleLittleEndian(animation.AsSpan(0x49)), "0x90ea10");
        TestAssert.Equal(0xFF02251Fu, BinaryPrimitives.ReadUInt32LittleEndian(animation.AsSpan(0x4D)), "0x8251ce");
        // The server's hold flags (0x4 queues, 0x7a4ab0) become Riot's loop flag for an idle (protocol.150-level-prop-clip-flags).
        TestAssert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(animation.AsSpan(0x51)), "0x90e9fa");
        TestAssert.Equal((byte)0, animation[0x55], "command (0x82522c)");

        var capture = Wire(DominionPackets.CapturePointEvent(0x40030000, 7, 2, parFlex: false));
        TestAssert.Equal(12, capture.Length);
        TestAssert.Equal((byte)0xCF, capture[0]);
        TestAssert.Equal(0x40030000u, BinaryPrimitives.ReadUInt32LittleEndian(capture.AsSpan(5)), "0x82508c");
        TestAssert.Equal((byte)0, capture[0xB], "command (0x8250bb)");
    }
}

/// <summary>Patch 150, the Basic Tutorial's voice line packet (PlayVOAudioEvent 0x77, case 0x8260d8).</summary>
public static class Patch150TutorialChecks
{
    [Check("protocol.150-play-vo-audio-event")]
    public static void TheVoiceLinePacketCarriesTheAudioEventType()
    {
        var packet = TutorialPackets.PlayVoAudioEvent("Tutorial", "Tutorial_Intro", callback: true, audioEventId: 0x40000102);
        TestAssert.Equal(138, packet.Plaintext.Length, "132 size");
        var wire = Patch150Wire.ToClient(packet.Channel, packet.Plaintext.Span, new Patch150Units())!;
        TestAssert.Equal(139, wire.Length);
        TestAssert.Equal((byte)0x77, wire[0]);
        TestAssert.Equal((byte)'T', wire[5], "folder at 5");
        TestAssert.Equal("Tutorial_Intro", System.Text.Encoding.ASCII.GetString(wire, 0x45, 14), "event at 0x45");
        TestAssert.Equal((byte)1, wire[0x85], "callback type at 0x85 (0x826284)");
        TestAssert.Equal((byte)0, wire[0x86], "audio event type at 0x86 (0x8260db): 0, the 132 behaviour");
        TestAssert.Equal(0x40000102u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(0x87)), "net id at 0x87 (0x8262a6)");
    }
}

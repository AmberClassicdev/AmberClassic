using System.Buffers.Binary;
using System.Text;
using Amberline.Network.Protocol;

namespace Amberline.Tests.Network;

/// <summary>
/// Patch 150, client -> server packets whose layout changed (Patch150ClientPackets): each 150 sender read in the 150 executable,
/// its 132 counterpart in the 132 one, and the 132 layout the server parses after Patch150Wire.FromClient.
/// </summary>
public static class Patch150ClientPacketsChecks
{
    private const uint Hero = 0x40000001, Target = 0x40000010;

    private static byte[] Packet(byte opcode, int length)
    {
        var bytes = new byte[length];
        bytes[0] = opcode;
        return bytes;
    }

    [Check("protocol.150-move-order-header")]
    public static void MoveOrderTakesThe132Header()
    {
        // 150 0x6F: order @5, x @6, z @10, target @14, then the trail: 1-byte header (count 3 << 1), the unit net id, 1 mask byte,
        // two waypoint bytes.
        var order = new byte[18 + 1 + 4 + 3];
        order[0] = 0x6F;
        BinaryPrimitives.WriteUInt32LittleEndian(order.AsSpan(1), Hero);
        order[5] = 2;
        BinaryPrimitives.WriteSingleLittleEndian(order.AsSpan(6), 1234.5f);
        BinaryPrimitives.WriteSingleLittleEndian(order.AsSpan(10), 6789.25f);
        BinaryPrimitives.WriteUInt32LittleEndian(order.AsSpan(14), Target);
        order[18] = 3 << 1;
        BinaryPrimitives.WriteUInt32LittleEndian(order.AsSpan(19), Hero);
        order[23] = 0xA5;
        order[24] = 0x11;
        order[25] = 0x22;

        var request = Patch150Wire.FromClient(1, order);
        TestAssert.Equal((byte)0x76, request[0]);
        TestAssert.Equal(22 + 4 + 4 + 3, request.Length, "18-byte header -> 22, 1-byte trail header -> 4");
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(1)));
        TestAssert.Equal((byte)2, request[5], "order type unchanged");
        TestAssert.Equal(1234.5f, BinaryPrimitives.ReadSingleLittleEndian(request.AsSpan(6)), "x @6");
        TestAssert.Equal(0f, BinaryPrimitives.ReadSingleLittleEndian(request.AsSpan(10)), "y @10 is 0");
        TestAssert.Equal(6789.25f, BinaryPrimitives.ReadSingleLittleEndian(request.AsSpan(14)), "z @14");
        TestAssert.Equal(Target, BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(18)), "target @18");
        TestAssert.Equal((byte)0, request[22], "trail flag");
        TestAssert.Equal((byte)3, request[24], "trail count in byte 2");
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(26)), "trail net id");
        TestAssert.True(request.AsSpan(30).SequenceEqual(new byte[] { 0xA5, 0x11, 0x22 }), "mask and waypoints copied");

        var bare = new byte[18];
        bare[0] = 0x6F;
        bare[5] = 3;
        BinaryPrimitives.WriteUInt32LittleEndian(bare.AsSpan(14), Target);
        var short132 = Patch150Wire.FromClient(1, bare);
        TestAssert.Equal(22, short132.Length, "no trail");
        TestAssert.Equal(Target, BinaryPrimitives.ReadUInt32LittleEndian(short132.AsSpan(18)));
    }

    [Check("protocol.150-synch-version-request")]
    public static void SynchVersionDropsTheClock()
    {
        var version = new byte[265];
        version[0] = 0xBA;
        BinaryPrimitives.WriteUInt32LittleEndian(version.AsSpan(5), 0x01020304);
        Encoding.ASCII.GetBytes(LeagueProtocolConstants.VersionString).CopyTo(version.AsSpan(9));
        var request = Patch150Wire.FromClient(1, version);
        TestAssert.Equal(269, request.Length, "265 -> 269");
        TestAssert.Equal((byte)0xC6, request[0]);
        TestAssert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(5)), "132 clock @5");
        TestAssert.Equal(0x01020304u, BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(9)), "network value @9");
        TestAssert.Equal(LeagueProtocolConstants.VersionString,
            Encoding.ASCII.GetString(request, 13, LeagueProtocolConstants.VersionString.Length), "version @13");
    }

    [Check("protocol.150-chat-and-loading-requests")]
    public static void ChatAndLoadingRequests()
    {
        // Chat has no opcode: its first byte is the sender id's, never renumbered.
        var chat = new byte[13 + 3];
        chat[0] = 0x50;
        BinaryPrimitives.WriteUInt32LittleEndian(chat.AsSpan(8), 2);
        TestAssert.True(Patch150Wire.FromClient(ChatPackets.Channel, chat).AsSpan().SequenceEqual(chat), "chat unchanged");

        var join = new byte[] { 0x64, 1, 0, 0, 0, 7, 0, 0, 0 };
        var join132 = Patch150Wire.FromClient(LeagueProtocolConstants.LoadingChannel, join);
        TestAssert.Equal(12, join132.Length, "RequestJoinTeam 9 -> 12");
        TestAssert.Equal((byte)0x64, join132[0]);
        TestAssert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(join132.AsSpan(4)));
        TestAssert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(join132.AsSpan(8)));
    }

    [Check("protocol.150-client-only-packets")]
    public static void PacketsWithout132Counterpart()
    {
        TestAssert.Equal(Patch150ClientPackets.AntiBot132, Patch150Wire.FromClient(1, new byte[] { 0xDC, 0, 0, 0, 0, 4, 1, 0, 9 })[0], "anti-bot");
        TestAssert.Equal(Patch150ClientPackets.TipEvent, Patch150Wire.FromClient(1, Packet(0x46, 24))[0], "tip event");
        TestAssert.Equal(Patch150ClientPackets.UnknownE7, Patch150Wire.FromClient(1, Packet(0xE7, 15))[0], "0xE7");
        // A 150 packet that only changed number still takes the 132 one.
        TestAssert.Equal((byte)0x88, Patch150Wire.FromClient(1, new byte[] { 0x80, 1, 0, 0, 0x40, 0xE9, 3, 0, 0 })[0], "buy");
    }
}

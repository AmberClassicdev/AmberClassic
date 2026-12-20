using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Tests.Network;

/// <summary>
/// Patch 150, waypoint entries (Patch150Movement). The group header is unchanged ([op][u32][sync id @5][count i16 @9]); each entry's
/// 132 u32 header (count in bits 16-22, teleport flag bit 0; 132 0x489d90 / 0x48a250) is one byte (count &lt;&lt; 1 | teleport) in 150
/// (0x4c0c90 / 0x4c0f80); the rest of the entry is unchanged. EnterVisibility's route and dash entries go through the same readers
/// (150 0x8541b0 -> 0x8540e0 / 0x854070).
/// </summary>
public static class Patch150MovementChecks
{
    private const uint Hero = 0x40000001;
    private static readonly NavigationBounds Bounds = new(0, 14000, 0, 14000);

    [Check("protocol.150-waypoint-group-teleport")]
    public static void TeleportEntryHeaderIsOneByte()
    {
        var packet = VisionPackets.Teleport(Hero, new Position2(1000, 2000), teleportId: 5, Bounds, syncId: 9);
        TestAssert.Equal(11 + 13, packet.Plaintext.Length, "132 size");
        var p = packet.Plaintext.Span;
        var wire = Patch150Wire.ToClient(packet.Channel, p)!;
        TestAssert.Equal(11 + 10, wire.Length);
        TestAssert.Equal((byte)0x5E, wire[0]);
        TestAssert.True(p[1..11].SequenceEqual(wire.AsSpan(1, 10)), "group header unchanged");
        TestAssert.Equal((byte)((1 << 1) | 1), wire[11], "entry header: one point, teleport");
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(12)), "net id");
        TestAssert.Equal((byte)5, wire[16], "teleport id");
        TestAssert.True(p[20..].SequenceEqual(wire.AsSpan(17)), "point unchanged");
        TestAssert.Equal(Walk150Group(wire, withSpeed: false), wire.Length, "150 reader consumes the packet exactly");
    }

    [Check("protocol.150-waypoint-group-staged-teleport")]
    public static void StagedTeleportKeepsBothEntries()
    {
        var packet = VisionPackets.Teleport(Hero, new Position2(1000, 2000), teleportId: 6, Bounds, staging: new Position2(1200, 2200));
        var wire = Patch150Wire.ToClient(packet.Channel, packet.Plaintext.Span)!;
        TestAssert.Equal(11 + 2 * 10, wire.Length);
        TestAssert.Equal((short)2, BinaryPrimitives.ReadInt16LittleEndian(wire.AsSpan(9)), "entry count");
        TestAssert.Equal((byte)3, wire[11]);
        TestAssert.Equal((byte)5, wire[16], "staging teleport id");
        TestAssert.Equal((byte)3, wire[21]);
        TestAssert.Equal((byte)6, wire[26], "teleport id");
        TestAssert.Equal(Walk150Group(wire, withSpeed: false), wire.Length);
    }

    [Check("protocol.150-waypoint-group-routes")]
    public static void MultiPointRoutesWalkExactly()
    {
        // Two entries: a long route mixing byte deltas and shorts, then a one-point route.
        var route = new[] { new Position2(1000, 1000), new Position2(1100, 1050), new Position2(3000, 1060), new Position2(3010, 5000),
            new Position2(3020, 5010), new Position2(3030, 9000) };
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.ASCII, leaveOpen: true))
        {
            writer.Write((byte)0x65);
            writer.Write(0u);
            writer.Write(42);
            writer.Write((short)2);
            VisionPackets.WriteWaypointEntry(writer, Hero, route, Bounds);
            VisionPackets.WriteWaypointEntry(writer, Hero + 1, [new Position2(500, 500)], Bounds);
        }
        var p = stream.ToArray();
        var wire = Patch150Wire.ToClient(LeagueProtocolConstants.LowPriorityChannel, p)!;
        TestAssert.Equal(p.Length - 6, wire.Length, "two headers lose 3 bytes each");
        TestAssert.Equal((byte)(route.Length << 1), wire[11], "first header");
        TestAssert.Equal(Walk150Group(wire, withSpeed: false), wire.Length);
    }

    [Check("protocol.150-waypoint-group-with-speed")]
    public static void DashEntryHeaderIsOneByte()
    {
        var packet = VisionPackets.Dash(Hero, new Position2(1000, 2000), new Position2(1400, 2300), 1200.0f, Bounds, syncId: 7,
            followNetId: 0x40000002, followDistance: 50.0f, gravity: 20.0f, followBackDistance: 10.0f);
        var p = packet.Plaintext.Span;
        var wire = Patch150Wire.ToClient(packet.Channel, p)!;
        TestAssert.Equal(p.Length - 3, wire.Length);
        TestAssert.Equal((byte)0x61, wire[0]);
        TestAssert.True(p[1..11].SequenceEqual(wire.AsSpan(1, 10)), "group header unchanged");
        TestAssert.Equal((byte)(2 << 1), wire[11], "entry header: two points, no teleport");
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(12)), "net id");
        TestAssert.Equal(1200.0f, BinaryPrimitives.ReadSingleLittleEndian(wire.AsSpan(16)), "speed @0");
        TestAssert.Equal(20.0f, BinaryPrimitives.ReadSingleLittleEndian(wire.AsSpan(20)), "gravity @4");
        TestAssert.Equal(0x40000002u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(16 + 0x11)), "follow net id @0x11");
        TestAssert.Equal(50.0f, BinaryPrimitives.ReadSingleLittleEndian(wire.AsSpan(16 + 0x15)), "follow distance @0x15");
        TestAssert.Equal(10.0f, BinaryPrimitives.ReadSingleLittleEndian(wire.AsSpan(16 + 0x19)), "back distance @0x19");
        TestAssert.True(p[19..].SequenceEqual(wire.AsSpan(16)), "speed data and points unchanged");
        TestAssert.Equal(Walk150Group(wire, withSpeed: true), wire.Length);
    }

    [Check("protocol.150-waypoint-group-truncated")]
    public static void TruncatedGroupIsNotSent()
    {
        var packet = VisionPackets.Teleport(Hero, new Position2(1000, 2000), teleportId: 5, Bounds);
        var p = packet.Plaintext.Span[..^2];
        TestAssert.True(Patch150Wire.ToClient(packet.Channel, p) is null, "a group the edge cannot walk is dropped");
    }

    [Check("protocol.150-enter-visibility-route")]
    public static void EnterVisibilityRouteEntryHeaderIsOneByte()
    {
        var route = new[] { new Position2(1000, 1000), new Position2(1300, 1100), new Position2(4000, 1200) };
        var movement = VisionPackets.RouteMovementData(Hero, route, Bounds, syncId: 12, teleportId: 3)!;
        var packet = VisionPackets.EnterVisibilityClient(Hero, isHero: true, movementData: movement);
        var p = packet.Plaintext.Span;
        var wire = Patch150Wire.ToClient(packet.Channel, p)!;
        // 132: movement type @7, sync id @8, entry header @12. 150: +2 nested block, +4 stack count: type @13, sync @14, header @18.
        TestAssert.Equal(p.Length + 6 - 3, wire.Length);
        TestAssert.Equal((byte)0xB7, wire[0]);
        TestAssert.Equal(VisionPackets.MovementDataRoute, wire[13], "movement type");
        TestAssert.Equal(12u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(14)), "sync id");
        TestAssert.Equal((byte)((3 << 1) | 1), wire[18], "entry header: three points, teleport");
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(19)), "net id");
        TestAssert.Equal((byte)3, wire[23], "teleport id");
        TestAssert.True(p[16..].SequenceEqual(wire.AsSpan(19)), "entry body unchanged");
        var offset = 18;
        TestAssert.True(Walk150Entry(wire, ref offset, withSpeed: false), "150 entry reader");
        TestAssert.Equal(wire.Length, offset);
    }

    [Check("protocol.150-enter-visibility-dash")]
    public static void EnterVisibilityDashEntryHeaderIsOneByte()
    {
        var movement = VisionPackets.DashMovementData(Hero, new Position2(1000, 2000), new Position2(1400, 2300), 900.0f, Bounds, syncId: 4);
        var packet = VisionPackets.EnterVisibilityClient(Hero, isHero: true, movementData: movement);
        var p = packet.Plaintext.Span;
        var wire = Patch150Wire.ToClient(packet.Channel, p)!;
        TestAssert.Equal(p.Length + 6 - 3, wire.Length);
        TestAssert.Equal(VisionPackets.MovementDataRouteWithSpeed, wire[13], "movement type");
        TestAssert.Equal((byte)(2 << 1), wire[18], "entry header: two points");
        TestAssert.Equal(900.0f, BinaryPrimitives.ReadSingleLittleEndian(wire.AsSpan(23)), "speed");
        var offset = 18;
        TestAssert.True(Walk150Entry(wire, ref offset, withSpeed: true), "150 entry reader");
        TestAssert.Equal(wire.Length, offset);
    }

    [Check("protocol.150-face-direction")]
    public static void FaceDirectionSnapsWithoutInterpolation()
    {
        // 150 0x810bb0: direction @5, flags @0x11 (bit 0 eInterpolate), lerp time @0x12. 132 0x782e10 reads only the direction.
        var packet = SpellPackets.FaceDirection(Hero, new Position3(0.6, 0, 0.8));
        var wire = Patch150Wire.ToClient(packet.Channel, packet.Plaintext.Span)!;
        TestAssert.Equal(22, wire.Length);
        TestAssert.Equal((byte)0x4D, wire[0]);
        TestAssert.True(packet.Plaintext.Span[1..].SequenceEqual(wire.AsSpan(1, 16)), "net id and direction unchanged");
        TestAssert.Equal((byte)0, wire[0x11], "no interpolation");
        TestAssert.Equal(0.0f, BinaryPrimitives.ReadSingleLittleEndian(wire.AsSpan(0x12)), "lerp time");
        // The doLerp form (DoLerp150 of the 150 authored scripts; Riot's turns at Lulu's Glitterlance): flags 1, the time kept.
        var lerp = SpellPackets.FaceDirection(Hero, new Position3(0.6, 0, 0.8), doLerp: true, lerpTime: 0.25f);
        var lerpWire = Patch150Wire.ToClient(lerp.Channel, lerp.Plaintext.Span)!;
        TestAssert.Equal(22, lerpWire.Length);
        TestAssert.True(wire.AsSpan(1, 16).SequenceEqual(lerpWire.AsSpan(1, 16)), "net id and direction as the plain turn");
        TestAssert.Equal((byte)1, lerpWire[0x11], "doLerp");
        TestAssert.Equal(0.25f, BinaryPrimitives.ReadSingleLittleEndian(lerpWire.AsSpan(0x12)), "lerp time");
    }

    [Check("protocol.150-waypoint-list")]
    public static void WaypointListIsUnchanged()
    {
        // 132 0x77d830 and 150 0x81c000: sync id @5, (size - 9) / 8 float pairs x, z from @9.
        var packet = VisionPackets.WaypointList(Hero, [new Position2(1000, 2000), new Position2(1500, 2500)], syncId: 3);
        var wire = Patch150Wire.ToClient(packet.Channel, packet.Plaintext.Span)!;
        TestAssert.Equal((byte)0xB6, wire[0]);
        TestAssert.True(packet.Plaintext.Span[1..].SequenceEqual(wire.AsSpan(1)), "body unchanged");
    }

    // The 150 group reader (0x4c0910 -> 0x4c0c90 / 0x4c0f80 -> 0x998a80): returns the offset it stops at.
    private static int Walk150Group(byte[] wire, bool withSpeed)
    {
        var offset = 11;
        var entries = BinaryPrimitives.ReadInt16LittleEndian(wire.AsSpan(9));
        for (var index = 0; index < entries; index++)
            if (!Walk150Entry(wire, ref offset, withSpeed)) return -1;
        return offset;
    }

    private static bool Walk150Entry(byte[] wire, ref int offset, bool withSpeed)
    {
        var header = wire[offset++];
        var count = header >> 1;
        if (count == 0) return false;
        offset += 4 + (header & 1) + (withSpeed ? Patch150Movement.SpeedParametersLength : 0);
        var flagBytes = count > 1 ? ((count - 2) >> 2) + 1 : 0;
        var flags = wire.AsSpan(offset, flagBytes).ToArray();
        offset += flagBytes + 4;
        for (var bit = 0; bit < 2 * (count - 1); bit++)
            offset += (flags[bit >> 3] & (1 << (bit & 7))) != 0 ? 1 : 2;
        return offset <= wire.Length;
    }
}

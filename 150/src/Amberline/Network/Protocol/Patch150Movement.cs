using System.Buffers.Binary;

namespace Amberline.Network.Protocol;

/// <summary>
/// 1.0.0.150 layout of the server's waypoint entries: WaypointGroup (132 0x65 -> 150 0x5E), WaypointGroupWithSpeed (132 0x68 -> 150 0x61)
/// and the route (type 2) or dash (type 1) entry at the end of EnterVisibility (132 0xC3 -> 150 0xB7).
/// <para>
/// Evidence. The group readers keep their header in both clients: <c>[op][u32 @1][sync id i32 @5][entry count i16 @9][entries @11]</c>
/// (132 0x489930 / 0x489b60, 150 0x4c0910 / 0x4c0ad0, "MovementHelper::HandleGroupPacketT"). The entry reader changed:
/// <list type="bullet">
/// <item>132 HandleWaypoint 0x489d90 and its speed twin 0x48a250 read a <b>u32</b> header: point count = (header &gt;&gt; 16) &amp; 0x7f
/// (0x489dc1, 0x48a281), teleport flag = bit 0 (0x489e7d, 0x48a341); asserts "size &lt; 2048".</item>
/// <item>150 HandleWaypoint 0x4c0c90 and its speed twin 0x4c0f80 read a <b>u8</b> header: point count = header &gt;&gt; 1 (0x4c0cbe,
/// 0x4c0fb0), teleport flag = bit 0 (0x4c0d96, 0x4c108b); asserts "size &lt; 128". RiotZed 4.17 reads the same byte
/// (PathCompressedHeaderInfo: teleport the low bit, size the upper seven).</item>
/// </list>
/// Everything after the header is unchanged: net id u32, teleport id u8 when flagged (132 0x489e8d, 150 0x4c0da2), for the speed entry
/// the 0x21 bytes of speed parameters (132 0x48a37e, 150 0x4c10cd; read at the same offsets by 132 0x7644e0 and 150 0x859410: speed @0,
/// gravity @4, u8 @0x10, follow net id @0x11, follow distance @0x15, back distance @0x19, travel time @0x1d), then the compressed points
/// (132 0x7612f0, 150 0x998a80: ((n - 2) &gt;&gt; 2) + 1 flag bytes when n &gt; 1, first point two shorts, then per coordinate a byte delta when
/// its flag bit is set, else a short; world = short * 2 + map centre, 132 0x761405 / 0x7667e0, 150 0x8f0aaa / 0x8e2990, same
/// formula and constants). The 150 EnterVisibility movement reader 0x8541b0 (132 0x7f34d0) dispatches type 1 to the speed entry
/// (150 0x854070 -> 0x4c0f80, 132 0x7f33d0 -> 0x48a250), type 2 to HandleWaypoint (150 0x8540e0 -> 0x4c0c90, 132 0x7f3440 -> 0x489d90)
/// and type 3 to the stop reader (150 0x853780, 132 0x7f2fd0: position x,z then facing x,z, unchanged).
/// </para>
/// <para>
/// So each 4-byte 132 header becomes one byte <c>(count &lt;&lt; 1) | teleport</c>; a 132 header sent as is was read by the 150 client as
/// a count of (low byte &gt;&gt; 1) followed by the rest of the u32 as the net id: every route, dash, teleport and reveal-with-route
/// was misread from its first entry on.
/// </para>
/// </summary>
public static class Patch150Movement
{
    /// <summary>The speed parameters between the teleport id and the points of a WaypointGroupWithSpeed entry (both clients).</summary>
    public const int SpeedParametersLength = 0x21;

    /// <summary>Offset of the first entry in a 0x65 / 0x68 group (both clients).</summary>
    public const int GroupEntriesOffset = 11;

    private enum EntryResult { Malformed, Stop, Next }

    /// <summary>
    /// The 150 bytes of a 132 WaypointGroup (<paramref name="withSpeed"/> false) or WaypointGroupWithSpeed (true), opcode kept (the caller
    /// sets it). Null when the 132 packet cannot be walked: the 150 client would misread it, so it is not sent.
    /// </summary>
    public static byte[]? Group(ReadOnlySpan<byte> p, bool withSpeed)
    {
        if (p.Length < GroupEntriesOffset) return null;
        var entries = BinaryPrimitives.ReadInt16LittleEndian(p[9..]);
        using var output = new MemoryStream(p.Length);
        output.Write(p[..GroupEntriesOffset]);
        var offset = GroupEntriesOffset;
        for (var index = 0; index < entries; index++)
        {
            var result = Entry(p, ref offset, withSpeed, output);
            if (result == EntryResult.Malformed) return null;
            if (result == EntryResult.Stop) break;
        }
        // A count-0 entry ends the client's loop (132 0x489e23, 150 0x4c0d20): what follows is never read, keep it as is.
        if (offset < p.Length) output.Write(p[offset..]);
        return output.ToArray();
    }

    /// <summary>
    /// A 132 EnterVisibility (0xC3, still in the 132 layout) whose route (type 2) or dash (type 1) movement entry has the 150 one-byte
    /// header; other packets (stop data, no movement data, unparsable) come back unchanged.
    /// Body: <c>[op][net id][item count u8][7-byte items][look-at u8, 12 bytes when set][type u8][sync id u32][entry]</c>.
    /// </summary>
    public static byte[] EnterVisibility(ReadOnlySpan<byte> p)
    {
        const int body = 5;
        if (p.Length < body + 2) return p.ToArray();
        var lookAt = body + 1 + p[body] * 7;
        if (lookAt >= p.Length) return p.ToArray();
        var type = lookAt + 1 + (p[lookAt] != 0 ? 12 : 0);
        if (type >= p.Length || p[type] is not (VisionPackets.MovementDataRouteWithSpeed or VisionPackets.MovementDataRoute))
            return p.ToArray();
        var entry = type + 5;
        using var output = new MemoryStream(p.Length);
        output.Write(p[..entry]);
        var offset = entry;
        if (Entry(p, ref offset, p[type] == VisionPackets.MovementDataRouteWithSpeed, output) == EntryResult.Malformed)
            return p.ToArray();
        if (offset < p.Length) output.Write(p[offset..]);
        return output.ToArray();
    }

    private static EntryResult Entry(ReadOnlySpan<byte> p, ref int offset, bool withSpeed, MemoryStream output)
    {
        if (offset + 4 > p.Length) return EntryResult.Malformed;
        var header = BinaryPrimitives.ReadUInt32LittleEndian(p[offset..]);
        var count = (int)((header >> 16) & 0x7F);
        var teleport = (header & 1) != 0;
        offset += 4;
        output.WriteByte((byte)((count << 1) | (teleport ? 1 : 0)));
        if (count == 0) return EntryResult.Stop;
        var start = offset;
        offset += 4 + (teleport ? 1 : 0) + (withSpeed ? SpeedParametersLength : 0);
        if (offset > p.Length || !SkipPoints(p, ref offset, count)) return EntryResult.Malformed;
        output.Write(p[start..offset]);
        return EntryResult.Next;
    }

    /// <summary>Walks the compressed points of an entry as the decoder (132 0x7612f0, 150 0x998a80) does.</summary>
    private static bool SkipPoints(ReadOnlySpan<byte> p, ref int offset, int count)
    {
        var flagBytes = count > 1 ? ((count - 2) >> 2) + 1 : 0;
        if (offset + flagBytes + 4 > p.Length) return false;
        var flags = p.Slice(offset, flagBytes);
        offset += flagBytes + 4;
        for (var bit = 0; bit < 2 * (count - 1); bit++)
        {
            offset += (flags[bit >> 3] & (1 << (bit & 7))) != 0 ? 1 : 2;
            if (offset > p.Length) return false;
        }
        return true;
    }
}

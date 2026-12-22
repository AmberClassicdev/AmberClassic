using System.Buffers.Binary;

namespace Amberline.Network.Protocol;

/// <summary>
/// The teleports one client has not acknowledged yet. A 0x65 or 0x68 entry can carry the unit's teleport id behind its flag bit; the client
/// seats the unit on the entry's first point when that id differs from the last one it holds for the unit, and answers every flagged entry in
/// a 0x7B, for a unit it does not hold too (1.0.0.132 client: the entry reader 0x489D90, the 0x65 handler 0x489930, the 0x68 handler 0x489B60).
/// Both packets are unsequenced, so the teleport's own 0x65 can be lost or arrive after the next route, whose higher sync id then shuts it out:
/// without the id on that route the unit slides to its new place. Recorded 1.0.0.132 games (264 games, 24,653 hero teleports, 22 December 2026):
/// 99 % of the routes in the 50 ms after a teleport repeat its flag and id, 85 % at 50 to 100 ms, 64 % after that and falling, with a cut that
/// changes from game to game (median 117 ms), and so do 12 of the 14 dashes in the first 100 ms. Reconstruction: the server's rule is not
/// recorded; repeating the id until the client's own answer comes back is the reading that fits those numbers.
/// </summary>
public sealed class TeleportFlags
{
    public const byte AcknowledgementOpcode = 0x7B;
    private readonly Dictionary<uint, byte> _pending = new();

    /// <summary>The id a route or dash of <paramref name="netId"/> has to repeat, or null.</summary>
    public byte? Pending(uint netId) => _pending.TryGetValue(netId, out var id) ? id : null;

    /// <summary>The unit was created or revealed anew on the client: what it holds no longer comes from the teleport.</summary>
    public void Forget(uint netId) => _pending.Remove(netId);

    /// <summary>Notes the teleports of an outgoing <see cref="VisionPackets.Teleport"/>; of a unit's staging and final entries the last counts.</summary>
    public void NoteSent(ReadOnlySpan<byte> packet)
    {
        const int entryLength = 13;
        if (packet.Length < 11 + entryLength || packet[0] != VisionPackets.TeleportOpcode ||
            packet.Length != 11 + BinaryPrimitives.ReadInt16LittleEndian(packet[9..]) * entryLength) return;
        for (var at = 11; at < packet.Length; at += entryLength)
            if (BinaryPrimitives.ReadUInt32LittleEndian(packet[at..]) == 0x0001_0001u)
                _pending[BinaryPrimitives.ReadUInt32LittleEndian(packet[(at + 4)..])] = packet[at + 8];
    }

    /// <summary>
    /// Reads the client's answer: 0x7B, a zero net id, the sync id of the packet it answers, a count, then a net id and a teleport id for
    /// each flagged entry. An answer to an older teleport of the unit leaves the newer one waiting.
    /// </summary>
    public void Acknowledge(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < 10 || packet[0] != AcknowledgementOpcode) return;
        for (int index = 0, at = 10; index < packet[9] && at + 5 <= packet.Length; index++, at += 5)
        {
            var netId = BinaryPrimitives.ReadUInt32LittleEndian(packet[at..]);
            if (_pending.TryGetValue(netId, out var id) && id == packet[at + 4]) _pending.Remove(netId);
        }
    }

    /// <summary>A one-entry 0x68 (<see cref="VisionPackets.Dash"/>) with the unit's unanswered teleport id, or the packet as it is.</summary>
    public PlaintextPacket Mark(PlaintextPacket dash)
    {
        const int header = 11, idAt = header + 8;
        var bytes = dash.Plaintext.Span;
        if (bytes.Length <= idAt || bytes[0] != VisionPackets.DashOpcode || BinaryPrimitives.ReadInt16LittleEndian(bytes[9..]) != 1 ||
            (bytes[header] & 1) != 0 || Pending(BinaryPrimitives.ReadUInt32LittleEndian(bytes[(header + 4)..])) is not { } id) return dash;
        var marked = new byte[bytes.Length + 1];
        bytes[..idAt].CopyTo(marked);
        marked[header] |= 1;
        marked[idAt] = id;
        bytes[idAt..].CopyTo(marked.AsSpan(idAt + 1));
        return new PlaintextPacket(dash.Channel, marked, dash.Encrypt, dash.Reliability, dash.EntityReferences);
    }
}

using System.Buffers.Binary;

namespace Amberline.Network.Protocol;

/// <summary>
/// 1.0.0.150: several channel-3 packets in one, as Riot's server sent them (packet 0xFF).
/// <para>
/// Evidence: the LoLReplay player replays of patch 1.0.0.150 (October 2012). On channel 3, 25 248 of one game's reliable ENet sends are
/// batches of 2 to 49 packets (at most 513 bytes); every batch of three games walks to its exact end with this layout
/// (150/tools/protocol/replaycap.py): u8 0xFF, u8 packet count; the first packet as u8 size then the whole packet; each next one a
/// bitfield byte (bits 2-7 the size of the packet after its 5-byte header, 63 = a size byte follows; bit 0 set = same opcode as the
/// previous packet, else an opcode byte; bit 1 set = net id of the previous packet plus an i8, else a u32 net id), then its bytes
/// after the header. Every packet keeps its own opcode, net id and body, so the client reads each as if it came alone.
/// </para>
/// </summary>
public static class Patch150Batch
{
    public const byte Opcode = 0xFF;

    /// <summary>Largest batch built here: Riot's largest was 513 bytes.</summary>
    public const int MaxBytes = 512;

    /// <summary>Whether a 150 packet can go in a batch: a header (opcode, net id) and a size the one-byte fields hold.</summary>
    public static bool Fits(ReadOnlySpan<byte> packet) => packet.Length is >= 5 and <= 255 && packet[0] != Opcode;

    /// <summary>
    /// The packets to send for these 150 packets, in order: runs of two or more as batches of at most <see cref="MaxBytes"/> bytes and 255
    /// packets, a packet left alone as it was. Every packet must <see cref="Fits"/>.
    /// </summary>
    public static List<byte[]> Build(IReadOnlyList<byte[]> packets)
    {
        ArgumentNullException.ThrowIfNull(packets);
        packets = GroupEffects(packets);
        var output = new List<byte[]>();
        var batch = new List<byte>(MaxBytes);
        var count = 0;
        byte[]? first = null;
        byte opcode = 0;
        uint netId = 0;

        void Close()
        {
            if (count == 1) output.Add(first!);
            else if (count > 1)
            {
                batch[1] = (byte)count;
                output.Add(batch.ToArray());
            }
            batch.Clear();
            count = 0;
            first = null;
        }

        foreach (var packet in packets)
        {
            if (!Fits(packet)) throw new ArgumentException("A batched packet needs a header and at most 255 bytes.", nameof(packets));
            var id = BinaryPrimitives.ReadUInt32LittleEndian(packet.AsSpan(1));
            var delta = unchecked((int)(id - netId));
            var sameOpcode = count > 0 && packet[0] == opcode;
            var near = count > 0 && delta is >= sbyte.MinValue and <= sbyte.MaxValue;
            var body = packet.Length - 5;
            var length = count == 0 ? 3 + packet.Length : 1 + (sameOpcode ? 0 : 1) + (near ? 1 : 4) + (body >= 63 ? 1 : 0) + body;
            if (count > 0 && (count == byte.MaxValue || batch.Count + length > MaxBytes))
            {
                Close();
                sameOpcode = near = false;
                length = 3 + packet.Length;
            }
            if (count == 0)
            {
                batch.Add(Opcode);
                batch.Add(0);
                batch.Add((byte)packet.Length);
                batch.AddRange(packet);
                first = packet;
            }
            else
            {
                batch.Add((byte)((Math.Min(body, 63) << 2) | (near ? 2 : 0) | (sameOpcode ? 1 : 0)));
                if (!sameOpcode) batch.Add(packet[0]);
                if (near) batch.Add(unchecked((byte)(sbyte)delta));
                else batch.AddRange(packet.AsSpan(1, 4).ToArray());
                if (body >= 63) batch.Add((byte)body);
                batch.AddRange(packet.AsSpan(5).ToArray());
            }
            opcode = packet[0];
            netId = id;
            count++;
        }
        Close();
        return output;
    }

    private const byte FxCreateGroup150 = 0x85;
    private const byte FxKill150 = 0x37;

    /// <summary>
    /// 1.0.0.150 (20 December 2026): the effect creations of one flush as Riot's server sent them, one FXCreateGroup (0x85) holding every effect
    /// created in the frame, the effects of one group header (package, name, flags, bones) as entries of one group, after the frame's other
    /// events and before its replication (0xC1) and movement (0x5E) packets. Replays 150: 3 143 spectator frames with an effect, one 0x85
    /// each, the last packet of the frame in 3 079; player replays 14aa and 5f6e: 5 984 frames, 9 with two 0x85, the packets after it
    /// 0xC1 and 0x5E above all. Ours sent one 0x85 per effect where the event made it, so Kha'Zix's E missile (0x3A) followed its
    /// Khazix_E_cas. The merged packet keeps at most 255 bytes (a batch member); the rest starts a second one. A flush that kills one of
    /// its moved creations (FXKill 0x37 after it) or whose creations carry different net id headers keeps its packets as they are.
    /// </summary>
    internal static IReadOnlyList<byte[]> GroupEffects(IReadOnlyList<byte[]> packets)
    {
        var first = -1;
        var count = 0;
        for (var index = 0; index < packets.Count; index++)
        {
            if (packets[index].Length < 6 || packets[index][0] != FxCreateGroup150) continue;
            if (first < 0) first = index;
            else if (!packets[index].AsSpan(1, 4).SequenceEqual(packets[first].AsSpan(1, 4))) return packets;
            count++;
        }
        if (count == 0) return packets;
        var end = packets.Count;
        while (end > first && packets[end - 1].Length > 0 && packets[end - 1][0] is 0xC1 or 0x5E) end--;
        for (var index = first; index < end; index++)
            if (packets[index].Length > 0 && packets[index][0] == FxKill150) return packets;
        if (count == 1 && end - 1 >= 0 && packets[end - 1][0] == FxCreateGroup150) return packets;
        // Each 150 group: package u32, name u32, flags u16, target bone u32, bone u32, u8 entry count, then 56-byte entries.
        var groups = new List<(byte[] Header, List<byte[]> Entries)>();
        for (var index = first; index < end; index++)
        {
            var packet = packets[index];
            if (packet.Length < 6 || packet[0] != FxCreateGroup150) continue;
            var at = 6;
            for (var group = 0; group < packet[5]; group++)
            {
                if (at + 19 > packet.Length) return packets;
                var header = packet.AsSpan(at, 18).ToArray();
                var entries = packet[at + 18];
                if (at + 19 + 56 * entries > packet.Length) return packets;
                var slot = groups.FindIndex(held => held.Header.AsSpan().SequenceEqual(header));
                if (slot < 0) { groups.Add((header, new List<byte[]>())); slot = groups.Count - 1; }
                for (var entry = 0; entry < entries; entry++) groups[slot].Entries.Add(packet.AsSpan(at + 19 + 56 * entry, 56).ToArray());
                at += 19 + 56 * entries;
            }
            if (at != packet.Length) return packets;
        }
        var merged = new List<byte[]>();
        var body = new List<byte>();
        var groupCount = 0;
        void Flush()
        {
            if (groupCount == 0) return;
            var bytes = new byte[6 + body.Count];
            bytes[0] = FxCreateGroup150;
            packets[first].AsSpan(1, 4).CopyTo(bytes.AsSpan(1));
            bytes[5] = (byte)groupCount;
            body.CopyTo(bytes, 6);
            merged.Add(bytes);
            body.Clear();
            groupCount = 0;
        }
        foreach (var (header, entries) in groups)
        {
            var taken = 0;
            while (taken < entries.Count)
            {
                var room = (255 - 6 - body.Count - 19) / 56;
                if (room < 1 || groupCount == byte.MaxValue) { Flush(); continue; }
                var part = Math.Min(room, Math.Min(entries.Count - taken, byte.MaxValue));
                body.AddRange(header);
                body.Add((byte)part);
                for (var entry = 0; entry < part; entry++) body.AddRange(entries[taken + entry]);
                groupCount++;
                taken += part;
            }
        }
        Flush();
        var output = new List<byte[]>(packets.Count);
        for (var index = 0; index < end; index++)
            if (packets[index].Length < 1 || packets[index][0] != FxCreateGroup150) output.Add(packets[index]);
        output.AddRange(merged);
        for (var index = end; index < packets.Count; index++) output.Add(packets[index]);
        return output;
    }

    /// <summary>The packets of a batch (the client's reading of it); null when the bytes do not walk to their exact end.</summary>
    public static List<byte[]>? Split(ReadOnlySpan<byte> batch)
    {
        if (batch.Length < 3 || batch[0] != Opcode) return null;
        var count = batch[1];
        var at = 2;
        var size = batch[at++];
        if (size < 5 || at + size > batch.Length) return null;
        var first = batch.Slice(at, size).ToArray();
        at += size;
        var output = new List<byte[]> { first };
        var opcode = first[0];
        var netId = BinaryPrimitives.ReadUInt32LittleEndian(first.AsSpan(1));
        for (var index = 1; index < count; index++)
        {
            if (at >= batch.Length) return null;
            var bits = batch[at++];
            if ((bits & 1) == 0)
            {
                if (at >= batch.Length) return null;
                opcode = batch[at++];
            }
            if ((bits & 2) != 0)
            {
                if (at >= batch.Length) return null;
                netId = unchecked(netId + (uint)(sbyte)batch[at++]);
            }
            else
            {
                if (at + 4 > batch.Length) return null;
                netId = BinaryPrimitives.ReadUInt32LittleEndian(batch[at..]);
                at += 4;
            }
            int body = bits >> 2;
            if (body == 63)
            {
                if (at >= batch.Length) return null;
                body = batch[at++];
            }
            if (at + body > batch.Length) return null;
            var packet = new byte[5 + body];
            packet[0] = opcode;
            BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(1), netId);
            batch.Slice(at, body).CopyTo(packet.AsSpan(5));
            at += body;
            output.Add(packet);
        }
        return at == batch.Length ? output : null;
    }
}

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

    /// <summary>
    /// Whether the channel-3 packets held for the batch must leave before <paramref name="packet"/>: it is a route (a WaypointGroup or a
    /// WaypointList, channel 4, sent at once) of a unit one of the <paramref name="held"/> packets (150 layout, net id at 1) names. Held,
    /// they reached the client after the route: a hero's stop to walk (0x33) after the walk it precedes, its attack (0x1A) after the stop
    /// that follows it. In the player replays of 1.0.0.150 (14aa14e8, 5f6e5c45, ac137bec: ENet order), a hero's stop and its route in one
    /// frame come stop first in 679 of 953, and an attack and the hero's one-point route attack first in 510 of 633.
    /// </summary>
    public static bool HeldBeforeRoute(PlaintextPacket packet, IReadOnlyList<byte[]> held)
    {
        ArgumentNullException.ThrowIfNull(packet);
        ArgumentNullException.ThrowIfNull(held);
        var bytes = packet.Plaintext.Span;
        if (held.Count == 0 || packet.Channel != LeagueProtocolConstants.LowPriorityChannel || bytes.Length == 0 ||
            bytes[0] is not (VisionPackets.TeleportOpcode or VisionPackets.WaypointListOpcode)) return false;
        foreach (var heldPacket in held)
        {
            var netId = BinaryPrimitives.ReadUInt32LittleEndian(heldPacket.AsSpan(1));
            foreach (var reference in packet.EntityReferences)
                if (reference.NetId == netId) return true;
        }
        return false;
    }

    /// <summary>Whether a 150 packet can go in a batch: a header (opcode, net id) and a size the one-byte fields hold.</summary>
    public static bool Fits(ReadOnlySpan<byte> packet) => packet.Length is >= 5 and <= 255 && packet[0] != Opcode;

    /// <summary>
    /// The packets to send for these 150 packets, in order: runs of two or more as batches of at most <see cref="MaxBytes"/> bytes and 255
    /// packets, a packet left alone as it was. Every packet must <see cref="Fits"/>.
    /// </summary>
    public static List<byte[]> Build(IReadOnlyList<byte[]> packets)
    {
        ArgumentNullException.ThrowIfNull(packets);
        packets = NestSpawns(GroupEffects(packets));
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

    private const byte SpawnMinion150 = 0x7A;
    private const byte EnterVisibility150 = 0xB7;
    private const byte Replication150 = 0xC1;

    /// <summary>
    /// 1.0.0.150 (20 December 2026): a script unit's creation (SpawnMinion 0x7A) followed by its EnterVisibility (0xB7) goes inside it, as Riot's
    /// server sent it: the 0xB7's u16 at 5 (bits 0-10) is the size of the nested block at 7, the block holds the 0x7A as {u16 size, packet}, then
    /// the 0xB7's own body follows. Riot 1.0.0.150 replays: 747 creations so (Elise's spiderlings, Yorick's ghouls, wards, TestCubeRender, Olaf's
    /// axe...), 296 alone (a unit the view does not see yet: no 0xB7 with it). The client's 0xB7 handler (0x49a600) reads the nested packets
    /// first, so it is the same creation then the same visibility. Ours sent the 0x7A, then a 0xB7 with an empty block (the new unit's
    /// replication 0xC1 between them, which now follows the 0xB7). A pair that would pass 255 bytes (a batch member) stays as it was.
    /// </summary>
    internal static IReadOnlyList<byte[]> NestSpawns(IReadOnlyList<byte[]> packets)
    {
        List<byte[]>? output = null;
        HashSet<int>? taken = null;
        for (var index = 0; index < packets.Count; index++)
        {
            if (taken?.Contains(index) == true) continue;
            var spawn = packets[index];
            var at = index + 1;
            // Our replication of the new unit (0xC1) sat between the two; Riot's nested 0xB7 follows nothing of the kind, the 0xC1 comes after.
            if (spawn.Length >= 5 && spawn[0] == SpawnMinion150)
                while (at < packets.Count && packets[at] is { Length: > 0 } between && between[0] == Replication150) at++;
            if (spawn.Length >= 5 && spawn[0] == SpawnMinion150 && at < packets.Count && packets[at] is { Length: >= 7 } visibility &&
                visibility[0] == EnterVisibility150 && visibility.AsSpan(1, 4).SequenceEqual(spawn.AsSpan(1, 4)) &&
                (BinaryPrimitives.ReadUInt16LittleEndian(visibility.AsSpan(5)) & 0x7FF) == 0 && visibility.Length + 2 + spawn.Length <= byte.MaxValue)
            {
                output ??= packets.Take(index).ToList();
                var nested = new byte[visibility.Length + 2 + spawn.Length];
                visibility.AsSpan(0, 5).CopyTo(nested);
                var flags = BinaryPrimitives.ReadUInt16LittleEndian(visibility.AsSpan(5));
                BinaryPrimitives.WriteUInt16LittleEndian(nested.AsSpan(5), (ushort)((flags & ~0x7FF) | (2 + spawn.Length)));
                BinaryPrimitives.WriteUInt16LittleEndian(nested.AsSpan(7), (ushort)spawn.Length);
                spawn.CopyTo(nested, 9);
                visibility.AsSpan(7).CopyTo(nested.AsSpan(9 + spawn.Length));
                output.Add(nested);
                (taken ??= []).Add(at);
                continue;
            }
            output?.Add(spawn);
        }
        return output ?? packets;
    }

    private const byte FxCreateGroup150 = 0x85;
    private const byte FxKill150 = 0x37;

    /// <summary>
    /// 1.0.0.150 (20 December 2026): the effect creations of one flush as Riot's server sent them, one FXCreateGroup (0x85) holding every effect
    /// created in the frame, the effects of one group header (package, name, flags, bones) as entries of one group, after the frame's other
    /// events and before its replication (0xC1) and movement (0x5E) packets. Replays 150: 3 143 spectator frames with an effect, one 0x85
    /// each, the last packet of the frame in 3 079; player replays 14aa and 5f6e: 5 984 frames, 9 with two 0x85, the packets after it
    /// 0xC1 and 0x5E above all. Ours sent one 0x85 per effect where the event made it, so Kha'Zix's E missile (0x3A) followed its
    /// Khazix_E_cas. The merged packet keeps at most 255 bytes (a batch member); the rest starts a second one. A flush whose
    /// creations carry different net id headers, or with a kill among them, keeps its packets as they are.
    /// </summary>
    internal static IReadOnlyList<byte[]> GroupEffects(IReadOnlyList<byte[]> packets)
    {
        packets = WithoutUnseenEffects(packets);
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

    /// <summary>
    /// An effect created and killed in one flush is not sent at all: 7 of the 187 417 FXKill of Riot's 1.0.0.150/151 replays name an effect
    /// created in the same frame, against 97 of 3 740 in ours (Kennen's kennen_ds_proc at the end of a charged attack, his marks, Leona's
    /// Sunlight), which the client could play for a moment.
    /// </summary>
    private static IReadOnlyList<byte[]> WithoutUnseenEffects(IReadOnlyList<byte[]> packets)
    {
        HashSet<uint>? created = null;
        HashSet<uint>? unseen = null;
        foreach (var packet in packets)
        {
            if (packet.Length > 6 && packet[0] == FxCreateGroup150)
            {
                if (!ForEachEffect(packet, static (_, _, id, ids) => ids.Add(id), created ??= new HashSet<uint>())) return packets;
            }
            else if (packet.Length == 9 && packet[0] == FxKill150 && created is not null && BitConverter.ToUInt32(packet, 5) is var killed && created.Contains(killed))
                (unseen ??= new HashSet<uint>()).Add(killed);
        }
        if (unseen is null) return packets;
        var output = new List<byte[]>(packets.Count);
        foreach (var packet in packets)
        {
            if (packet.Length == 9 && packet[0] == FxKill150 && unseen.Contains(BitConverter.ToUInt32(packet, 5))) continue;
            if (packet.Length <= 6 || packet[0] != FxCreateGroup150) { output.Add(packet); continue; }
            var groups = new List<(byte[] Header, List<byte[]> Entries)>();
            ForEachEffect(packet, (header, entry, id, held) =>
            {
                if (unseen.Contains(id)) return;
                if (held.Count == 0 || held[^1].Header != header) held.Add((header, new List<byte[]>()));
                held[^1].Entries.Add(entry);
            }, groups);
            if (groups.Count == 0) continue;
            var bytes = new List<byte>(packet.Length);
            bytes.AddRange(packet.AsSpan(0, 5));
            bytes.Add((byte)groups.Count);
            foreach (var (header, entries) in groups)
            {
                bytes.AddRange(header);
                bytes.Add((byte)entries.Count);
                foreach (var entry in entries) bytes.AddRange(entry);
            }
            output.Add(bytes.ToArray());
        }
        return output;
    }

    /// <summary>Reads the entries of one FXCreateGroup, each with its group's header and its effect id (@4); false when the bytes do not walk to their end.</summary>
    private static bool ForEachEffect<T>(byte[] packet, Action<byte[], byte[], uint, T> visit, T state)
    {
        var at = 6;
        for (var group = 0; group < packet[5]; group++)
        {
            if (at + 19 > packet.Length || at + 19 + 56 * packet[at + 18] > packet.Length) return false;
            var header = packet.AsSpan(at, 18).ToArray();
            for (var entry = 0; entry < packet[at + 18]; entry++)
            {
                var bytes = packet.AsSpan(at + 19 + 56 * entry, 56).ToArray();
                visit(header, bytes, BitConverter.ToUInt32(bytes, 4), state);
            }
            at += 19 + 56 * packet[at + 18];
        }
        return at == packet.Length;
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

namespace Amberline.Network.Protocol;

/// <summary>
/// The 1.0.0.132 batch packet (opcode 0xFF), as retail sent it on channel 3. Read from 264 LOLReplay recordings of that client
/// (archive.org lrpkts_420.7z, client MD5 d00b5d31…, January 2012): retail packed almost every reliable channel-3 packet of a tick
/// into one 0xFF, 2 to 76 packets and 513 bytes at most (<see cref="Fits"/>), and sent a lone packet as it is. Every recorded batch decodes with
/// nothing left over under this layout:
/// <list type="bullet">
/// <item><c>0xFF</c>, the packet count (u8);</item>
/// <item>the first packet: its length (u8) and the whole packet (opcode, net id, payload);</item>
/// <item>each next packet: a flag byte <c>b</c> — bit 0 set: same opcode as the previous packet, else the opcode follows; bit 1 set:
/// the net id is the previous one plus a signed byte that follows, else the u32 net id follows; <c>b &gt;&gt; 2</c> is the payload
/// length (past the opcode and the net id), 63 meaning that a length byte follows the net id; then the payload.</item>
/// </list>
/// The batch is ciphered as one packet: the whole 8-byte blocks with Blowfish, the tail left plain, no padding.
/// </summary>
public static class PacketBatch
{
    public const byte Opcode = 0xFF;
    public const byte Channel = LeagueProtocolConstants.CombatChannel;

    /// <summary>
    /// Retail closed a batch when its bytes so far plus the next packet's whole length (opcode and net id counted, not the shorter
    /// entry) reached 512: in 39 recordings every packet added to a batch (3,471,911 of them) has that sum at 511 or less, and the
    /// packets that opened the next batch of the same datagram have it at 512 or more (12,325 of 14,011; the other 1,686, at any size,
    /// are not explained). The largest batch is 513 bytes: 511 plus the two bytes an entry can cost over its packet.
    /// </summary>
    public const int MaxBytes = 512;

    /// <summary>Whether retail added a packet of <paramref name="packetLength"/> bytes to a batch of <paramref name="batchBytes"/> so far.</summary>
    public static bool Fits(int batchBytes, int packetLength) => batchBytes + packetLength < MaxBytes;

    public const int MaxPackets = 255;

    /// <summary>Whether a packet can go into a batch: opcode and net id present, first-packet length byte and later payload byte fit.</summary>
    public static bool CanCarry(ReadOnlySpan<byte> packet) =>
        packet.Length >= 5 && packet.Length <= byte.MaxValue && packet[0] != Opcode;

    /// <summary>
    /// Whether retail put this packet in a batch: reliable on channel 3 and carriable. The packets this server marks as not ciphered
    /// are all under one cipher block (5 to 7 bytes: 0x66 StartSpawn, 0x12 EndSpawn, 0x60 StartGame, 0x04, 0x5E, 0x3A…), and retail
    /// batched them like any other: in 39 recordings 0x66 opens a batch 38 times of 38, 0x12 is in one 38 times of 38 (last 37 times),
    /// 0x60 opens one 38 times of 38, and none of the three ever went alone. A packet marked not ciphered of a block or more stays out.
    /// </summary>
    public static bool Batches(PlaintextPacket packet) =>
        packet.Channel == Channel && packet.Reliability == LeaguePacketReliability.Reliable &&
        (packet.Encrypt || packet.Plaintext.Length < LegacyBlowfish.BlockSize) && CanCarry(packet.Plaintext.Span);

    /// <summary>The bytes <paramref name="packet"/> adds to a batch after <paramref name="previous"/> (null: it is the first).</summary>
    public static int EntryLength(ReadOnlySpan<byte> packet, ReadOnlySpan<byte> previous, bool first)
    {
        if (first) return 1 + packet.Length;
        var length = 1;
        if (packet[0] != previous[0]) length++;
        length += Delta(packet, previous) is null ? 4 : 1;
        var payload = packet.Length - 5;
        if (payload >= 63) length++;
        return length + payload;
    }

    /// <summary>The plaintext 0xFF packet for two or more packets, each accepted by <see cref="CanCarry"/>.</summary>
    public static byte[] Encode(IReadOnlyList<byte[]> packets)
    {
        if (packets.Count < 2 || packets.Count > MaxPackets)
            throw new ArgumentOutOfRangeException(nameof(packets), "A batch carries 2 to 255 packets.");
        var output = new List<byte>(MaxBytes + 2) { Opcode, (byte)packets.Count };
        var first = packets[0];
        if (!CanCarry(first)) throw new ArgumentException("The first packet cannot be batched.", nameof(packets));
        output.Add((byte)first.Length);
        output.AddRange(first);
        for (var index = 1; index < packets.Count; index++)
        {
            var packet = packets[index];
            var previous = packets[index - 1];
            if (!CanCarry(packet)) throw new ArgumentException($"Packet {index} cannot be batched.", nameof(packets));
            var payload = packet.Length - 5;
            var sameOpcode = packet[0] == previous[0];
            var delta = Delta(packet, previous);
            var flags = (sameOpcode ? 1 : 0) | (delta is null ? 0 : 2) | (Math.Min(payload, 63) << 2);
            output.Add((byte)flags);
            if (!sameOpcode) output.Add(packet[0]);
            if (delta is sbyte step) output.Add(unchecked((byte)step));
            else for (var offset = 1; offset < 5; offset++) output.Add(packet[offset]);
            if (payload >= 63) output.Add((byte)payload);
            for (var offset = 5; offset < packet.Length; offset++) output.Add(packet[offset]);
        }
        return output.ToArray();
    }

    /// <summary>Retail's cipher for a batch: Blowfish over the whole blocks, the tail as it is (no padding).</summary>
    public static byte[] Cipher(byte[] plaintext, LegacyBlowfishCipher cipher)
    {
        var aligned = plaintext.Length - plaintext.Length % LegacyBlowfish.BlockSize;
        if (aligned == 0) return (byte[])plaintext.Clone();
        var wire = new byte[plaintext.Length];
        cipher.Encrypt(plaintext.AsSpan(0, aligned)).CopyTo(wire, 0);
        plaintext.AsSpan(aligned).CopyTo(wire.AsSpan(aligned));
        return wire;
    }

    /// <summary>The packets of a plaintext batch (the inverse of <see cref="Encode"/>), or null when it does not decode exactly.</summary>
    public static IReadOnlyList<byte[]>? Decode(ReadOnlySpan<byte> batch)
    {
        if (batch.Length < 3 || batch[0] != Opcode) return null;
        var count = batch[1];
        var offset = 2;
        var firstLength = batch[offset++];
        if (firstLength < 5 || offset + firstLength > batch.Length) return null;
        var packets = new List<byte[]> { batch.Slice(offset, firstLength).ToArray() };
        offset += firstLength;
        var opcode = packets[0][0];
        var netId = BitConverter.ToUInt32(packets[0], 1);
        for (var index = 1; index < count; index++)
        {
            if (offset >= batch.Length) return null;
            var flags = batch[offset++];
            if ((flags & 1) == 0)
            {
                if (offset >= batch.Length) return null;
                opcode = batch[offset++];
            }
            if ((flags & 2) != 0)
            {
                if (offset >= batch.Length) return null;
                netId = unchecked((uint)(netId + (sbyte)batch[offset++]));
            }
            else
            {
                if (offset + 4 > batch.Length) return null;
                netId = BitConverter.ToUInt32(batch.Slice(offset, 4));
                offset += 4;
            }
            var payload = flags >> 2;
            if (payload == 63)
            {
                if (offset >= batch.Length) return null;
                payload = batch[offset++];
            }
            if (offset + payload > batch.Length) return null;
            var packet = new byte[5 + payload];
            packet[0] = opcode;
            BitConverter.GetBytes(netId).CopyTo(packet, 1);
            batch.Slice(offset, payload).CopyTo(packet.AsSpan(5));
            offset += payload;
            packets.Add(packet);
        }
        return offset == batch.Length ? packets : null;
    }

    private static sbyte? Delta(ReadOnlySpan<byte> packet, ReadOnlySpan<byte> previous)
    {
        var difference = (long)BitConverter.ToUInt32(packet[1..5]) - BitConverter.ToUInt32(previous[1..5]);
        // Retail never wrote -128: a step of -128 went as the whole net id (7 of the 20 254 batches of one recording).
        return difference is >= -sbyte.MaxValue and <= sbyte.MaxValue ? (sbyte)difference : null;
    }
}

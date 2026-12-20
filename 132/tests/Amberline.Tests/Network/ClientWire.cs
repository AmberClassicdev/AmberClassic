using Amberline.Network.Protocol;
using Amberline.Network.Transport;

namespace Amberline.Tests;

/// <summary>
/// What a stock 1.0.0.132 client makes of a received channel-3 payload: it decrypts the whole 8-byte blocks and, for a 0xFF batch
/// (<see cref="PacketBatch"/>), hands each packet in it to its handler in turn. The loopback checks that read the server's wire packet by
/// packet see each batched packet as its own receive event, padded and encrypted as the server sends a lone packet.
/// </summary>
internal static class ClientWire
{
    public static IEnumerable<LeagueEnetEvent> Unbatch(LeagueEnetEvent received, LegacyBlowfishCipher cipher)
    {
        if (received.Type != LeagueEnetEventType.Receive || received.Channel is not (3 or 4) ||
            received.Payload.Length < LegacyBlowfish.BlockSize)
            return [received];
        var plaintext = Plaintext(received.Payload, cipher);
        IReadOnlyList<byte[]>? packets = null;
        if (received.Channel == PacketBatch.Channel && plaintext[0] == PacketBatch.Opcode) packets = PacketBatch.Decode(plaintext);
        // A grouped 0xCD (ReplicationGroup): the client applies each unit's entry under the group's sync id, as if it came alone.
        else if (plaintext[0] == ReplicationGroup.Opcode && plaintext.Length > 10 && plaintext[9] > 1) packets = SplitReplication(plaintext);
        if (packets is null) return [received];
        return packets.Select(packet => new LeagueEnetEvent(received.Type, received.Peer, received.Channel, received.Data,
            packet.Length < LegacyBlowfish.BlockSize ? packet : cipher.Encrypt(packet), received.PacketFlags));
    }

    private static List<byte[]>? SplitReplication(byte[] packet)
    {
        var output = new List<byte[]>();
        var offset = 10;
        for (var entry = 0; entry < packet[9]; entry++)
        {
            var start = offset;
            if (offset + 5 > packet.Length) return null;
            var setMaps = packet[offset];
            offset += 5;
            for (var registry = 0; registry < 5; registry++)
            {
                if ((setMaps & (1 << registry)) == 0) continue;
                if (offset + 4 > packet.Length) return null;
                offset += 4 + 4 * System.Numerics.BitOperations.PopCount(System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(packet.AsSpan(offset)));
            }
            if (offset > packet.Length) return null;
            output.Add([.. packet.AsSpan(0, 9), 1, .. packet.AsSpan(start, offset - start)]);
        }
        // The server pads a lone packet to whole Blowfish blocks (LegacyBlowfishCipher.Encrypt): up to 7 trailing bytes the client never reads.
        return offset <= packet.Length && packet.Length - offset < LegacyBlowfish.BlockSize ? output : null;
    }

    /// <summary>A channel-3 payload as the client reads it, or each packet of a batch.</summary>
    public static IEnumerable<byte[]> Packets(byte[] payload, LegacyBlowfishCipher cipher)
    {
        if (payload.Length < LegacyBlowfish.BlockSize) return [payload];
        var plaintext = Plaintext(payload, cipher);
        return plaintext[0] == PacketBatch.Opcode && PacketBatch.Decode(plaintext) is { } packets ? packets : [plaintext];
    }

    private static byte[] Plaintext(byte[] payload, LegacyBlowfishCipher cipher)
    {
        var aligned = payload.Length - payload.Length % LegacyBlowfish.BlockSize;
        return [.. cipher.Decrypt(payload.AsSpan(0, aligned)), .. payload.AsSpan(aligned)];
    }
}

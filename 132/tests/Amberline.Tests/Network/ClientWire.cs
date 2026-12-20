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
        if (received.Type != LeagueEnetEventType.Receive || received.Channel != PacketBatch.Channel ||
            received.Payload.Length < LegacyBlowfish.BlockSize)
            return [received];
        var plaintext = Plaintext(received.Payload, cipher);
        if (plaintext[0] != PacketBatch.Opcode || PacketBatch.Decode(plaintext) is not { } packets) return [received];
        return packets.Select(packet => new LeagueEnetEvent(received.Type, received.Peer, received.Channel, received.Data,
            packet.Length < LegacyBlowfish.BlockSize ? packet : cipher.Encrypt(packet), received.PacketFlags));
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

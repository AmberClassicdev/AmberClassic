using System.Buffers.Binary;

namespace Amberline.Network.Protocol;

/// <summary>
/// Patch 150: the charged-cast update a client sends while a <c>UseChargeChanneling</c> spell charges (Varus's Piercing Arrow). The 132
/// client has no such packet, so the server gives it an opcode of its own past the 132 enum (<see cref="ClientOpcode"/>);
/// <see cref="Patch150Wire.FromClient"/> renames the 150 opcode <see cref="ClientOpcode150"/> to it.
/// <para>
/// Evidence: the 1.0.0.150 client executable (League of Legends.exe, live 0.0.0.133). Three senders build it and hand it to the gameplay
/// envelope with size 0x12: 0x9c0f70 (the charge position, no release bit), 0x837300 (the HUD charge control, release bit always set),
/// 0x910e00 (release bit from its argument). Layout: [0] opcode, [1..5] net id (the builder writes 0: the envelope's own hero),
/// [5] bits 0-5 slot, bit 6 summoner book, bit 7 release, [6..18] x, y, z. Reading bit 7 as the release is inferred from which sender sets
/// it and has not been checked against a running client.
/// </para>
/// </summary>
public static class ChargePackets
{
    /// <summary>The 1.0.0.150 client's opcode (one past the last packet of the shared enum, 0xE2).</summary>
    public const byte ClientOpcode150 = 0xE3;

    /// <summary>The server's own number for it (no 132 packet uses it).</summary>
    public const byte ClientOpcode = 0xF6;

    public const int Length = 18;

    public readonly record struct ChargeUpdate(int Slot, bool Summoner, bool Released, float X, float Y, float Z);

    public static ChargeUpdate? Parse(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < Length || payload[0] != ClientOpcode) return null;
        var flags = payload[5];
        var x = BinaryPrimitives.ReadSingleLittleEndian(payload[6..]);
        var y = BinaryPrimitives.ReadSingleLittleEndian(payload[10..]);
        var z = BinaryPrimitives.ReadSingleLittleEndian(payload[14..]);
        if (!float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z)) return null;
        return new ChargeUpdate(flags & 0x3F, (flags & 0x40) != 0, (flags & 0x80) != 0, x, y, z);
    }

    /// <summary>The packet as the server reads it (tests): internal opcode, net id 0 like the client's builder.</summary>
    public static byte[] Build(int slot, bool released, float x, float y, float z, bool summoner = false)
    {
        var payload = new byte[Length];
        payload[0] = ClientOpcode;
        payload[5] = (byte)((slot & 0x3F) | (summoner ? 0x40 : 0) | (released ? 0x80 : 0));
        BinaryPrimitives.WriteSingleLittleEndian(payload.AsSpan(6), x);
        BinaryPrimitives.WriteSingleLittleEndian(payload.AsSpan(10), y);
        BinaryPrimitives.WriteSingleLittleEndian(payload.AsSpan(14), z);
        return payload;
    }
}

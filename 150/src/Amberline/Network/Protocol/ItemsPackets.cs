using System.Buffers.Binary;

namespace Amberline.Network.Protocol;

public readonly record struct ShopOpenRequest(uint Header);
public readonly record struct BuyItemRequest(uint SenderNetId, uint ItemId);
public readonly record struct RemoveItemRequest(uint SenderNetId, byte Slot, bool Sell);
public readonly record struct SwapItemRequest(uint SenderNetId, byte SourceSlot, byte DestinationSlot);

public static class ItemsPackets
{
    // Shipped TEMPORARY_ITEM_SLOT_START. Retail's item routine places, uses
    // and removes a useOnBought item; using a visible slot would destroy it.
    public const int TemporaryItemSlot = 7;

    public static ShopOpenRequest ParseShopOpen(ReadOnlySpan<byte> payload)
    {
        Require(payload, 0x61, 5);
        return new(BinaryPrimitives.ReadUInt32LittleEndian(payload[1..]));
    }

    public static BuyItemRequest ParseBuyItem(ReadOnlySpan<byte> payload)
    {
        Require(payload, 0x88, 9);
        return new(
            BinaryPrimitives.ReadUInt32LittleEndian(payload[1..]),
            BinaryPrimitives.ReadUInt32LittleEndian(payload[5..]));
    }

    public static RemoveItemRequest ParseRemoveItem(ReadOnlySpan<byte> payload)
    {
        Require(payload, 0x09, 6);
        var packed = payload[5];
        return new(
            BinaryPrimitives.ReadUInt32LittleEndian(payload[1..]),
            (byte)(packed & 0x7F),
            (packed & 0x80) != 0);
    }

    public static SwapItemRequest ParseSwapItem(ReadOnlySpan<byte> payload)
    {
        Require(payload, 0x23, 7);
        return new(
            BinaryPrimitives.ReadUInt32LittleEndian(payload[1..]),
            payload[5],
            payload[6]);
    }

    public static PlaintextPacket BuyItem(
        uint heroNetId,
        int slot,
        uint itemId,
        int itemsInSlot,
        bool useOnBought)
    {
        using var writer = ProtocolEncoding.Writer(12, out var stream);
        writer.Write((byte)0x73);
        writer.Write(heroNetId);
        writer.Write((byte)slot);
        writer.Write(itemId);
        writer.Write((byte)itemsInSlot);
        writer.Write((byte)(useOnBought ? 1 : 0));
        writer.Flush();
        return Answer(stream, new LeaguePacketEntityReference(LeaguePacketEntityRole.Hero, heroNetId));
    }

    public static PlaintextPacket RemoveItem(uint heroNetId, int slot, int count)
    {
        using var writer = ProtocolEncoding.Writer(7, out var stream);
        writer.Write((byte)0x0B);
        writer.Write(heroNetId);
        writer.Write((byte)slot);
        writer.Write((byte)count);
        writer.Flush();
        return Answer(stream, new LeaguePacketEntityReference(LeaguePacketEntityRole.Hero, heroNetId));
    }

    public static PlaintextPacket SwapItem(uint heroNetId, int sourceSlot, int destinationSlot)
    {
        using var writer = ProtocolEncoding.Writer(7, out var stream);
        writer.Write((byte)0x45);
        writer.Write(heroNetId);
        writer.Write((byte)sourceSlot);
        writer.Write((byte)destinationSlot);
        writer.Flush();
        return Answer(stream, new LeaguePacketEntityReference(LeaguePacketEntityRole.Hero, heroNetId));
    }

    /// <summary>
    /// The server's own number for SetShopEnabled, which has no 132 packet; <c>Patch150Wire</c> sends it as the 150 opcode 0xED
    /// (PKT_S2C_SetShopEnabled_s by the client's OnNetworkRegister RTTI): [0xED][hero u32][enabled u8], 6 bytes.
    /// </summary>
    public const byte SetShopEnabledOpcode = 0xF9;

    /// <summary>The use answer of an item (<see cref="UseItem"/>).</summary>
    public const byte UseItemOpcode = 0xA8;

    public static PlaintextPacket SetShopEnabled(uint heroNetId, bool enabled)
    {
        using var writer = ProtocolEncoding.Writer(6, out var stream);
        writer.Write(SetShopEnabledOpcode);
        writer.Write(heroNetId);
        writer.Write(enabled);
        writer.Flush();
        return Answer(stream, new LeaguePacketEntityReference(LeaguePacketEntityRole.Hero, heroNetId));
    }

    public static PlaintextPacket UseItem(
        uint heroNetId,
        int slot,
        int items,
        int charges)
    {
        using var writer = ProtocolEncoding.Writer(8, out var stream);
        writer.Write(UseItemOpcode);
        writer.Write(heroNetId);
        writer.Write((byte)slot);
        writer.Write((byte)items);
        writer.Write((byte)charges);
        writer.Flush();
        return Answer(stream, new LeaguePacketEntityReference(LeaguePacketEntityRole.Hero, heroNetId));
    }

    public static PlaintextPacket SetItem(
        uint heroNetId,
        int slot,
        uint itemId,
        int count,
        int charges)
    {
        using var writer = ProtocolEncoding.Writer(12, out var stream);
        writer.Write((byte)0x57);
        writer.Write(heroNetId);
        writer.Write((byte)slot);
        writer.Write(itemId);
        writer.Write((byte)count);
        writer.Write((byte)charges);
        writer.Flush();
        return Answer(stream, new LeaguePacketEntityReference(LeaguePacketEntityRole.Hero, heroNetId));
    }

    private static PlaintextPacket Answer(
        MemoryStream stream,
        LeaguePacketEntityReference reference)
    {
        return ProtocolEncoding.Packet(
            LeagueProtocolConstants.CombatChannel,
            ProtocolEncoding.Finish(stream),
            encrypt: true,
            LeaguePacketReliability.Reliable,
            reference.NetId == 0 ? Array.Empty<LeaguePacketEntityReference>() : new[] { reference });
    }

    private static void Require(ReadOnlySpan<byte> payload, byte opcode, int length)
    {
        if (payload.Length != length || payload[0] != opcode)
            throw new ArgumentException($"Expected item packet 0x{opcode:X2} with {length} bytes.", nameof(payload));
    }
}

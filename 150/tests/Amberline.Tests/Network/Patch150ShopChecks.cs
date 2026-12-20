using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Tests.Network;

/// <summary>
/// Patch 150, shop, gold, emote, ping and chat packets as the server builds them (132 layout) and as the 150 client reads them
/// (handlers in 150/tools/protocol/PROTOCOL-150.md and the comments of Patch150Wire / Patch150Shop).
/// </summary>
public static class Patch150ShopChecks
{
    private const uint Hero = 0x40000001, Killed = 0x40000020;

    private static byte[]? Wire(PlaintextPacket packet) =>
        Patch150Wire.ToClient(packet.Channel, packet.Plaintext.Span, new Patch150Units());

    // 150 HeroInventory 0x921510: item u32 @5, slot @9, count @10, callout bit 6 of @11 (0x920fc0); no use-on-buy path.
    [Check("protocol.150-buy-item-answer")]
    public static void BuyItemAnswerTakesThe150Layout()
    {
        var wire = Wire(ItemsPackets.BuyItem(Hero, 3, 1001, 2, useOnBought: false))!;
        TestAssert.Equal(12, wire.Length);
        TestAssert.Equal((byte)0x6C, wire[0]);
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(1)));
        TestAssert.Equal(1001u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(5)), "item @5");
        TestAssert.Equal((byte)3, wire[9], "slot @9");
        TestAssert.Equal((byte)2, wire[10], "count @10");
        TestAssert.Equal(Patch150Shop.ItemCalloutBit, wire[11], "callout, as the 132 client always ran it (0x8802c0)");
        TestAssert.True(Wire(ItemsPackets.BuyItem(Hero, ItemsPackets.TemporaryItemSlot, 2037, 1, useOnBought: true)) is null,
            "a use-on-buy purchase is not sent: the 150 client would keep it in slot 7");
    }

    // 150 0x9214a0 -> 0x921310: item @5, slot @9, count @10, charges @11. RemoveItemAns (0x920df0: slot @5, count @6), SwapItemAns
    // (0x920190: @5, @6) and UseItemAns (0x920cc0: slot @5, count @6, charges @7) read the 132 offsets.
    [Check("protocol.150-inventory-answers")]
    public static void InventoryAnswersReachThe150Handlers()
    {
        var set = Wire(ItemsPackets.SetItem(Hero, 6, 3340, 1, 2))!;
        TestAssert.Equal(12, set.Length);
        TestAssert.Equal((byte)0x50, set[0]);
        TestAssert.Equal(3340u, BinaryPrimitives.ReadUInt32LittleEndian(set.AsSpan(5)), "item @5");
        TestAssert.Equal((byte)6, set[9], "slot @9");
        TestAssert.Equal((byte)1, set[10], "count @10");
        TestAssert.Equal((byte)2, set[11], "charges @11");

        foreach (var (packet, opcode, length) in new (PlaintextPacket, byte, int)[]
                 {
                     (ItemsPackets.RemoveItem(Hero, 4, 1), 0x0B, 7),
                     (ItemsPackets.SwapItem(Hero, 1, 5), 0x3D, 7),
                     (ItemsPackets.UseItem(Hero, 2, 3, 1), 0x9C, 8),
                 })
        {
            var source = packet.Plaintext.ToArray();
            var wire = Wire(packet)!;
            TestAssert.Equal(length, wire.Length);
            TestAssert.Equal(opcode, wire[0]);
            TestAssert.True(source.AsSpan(1).SequenceEqual(wire.AsSpan(1)), $"0x{opcode:X2} body unchanged");
        }
    }

    // 150 case 0x8249c6 (132 0x7fbfc2): the gold receiver @5, the source @9, gold f32 @13.
    [Check("protocol.150-unit-add-gold")]
    public static void UnitAddGoldKeepsItsOffsets()
    {
        var wire = Wire(CombatPackets.UnitAddGold(Killed, Hero, 25f))!;
        TestAssert.Equal(17, wire.Length);
        TestAssert.Equal((byte)0x22, wire[0]);
        TestAssert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(1)), "header net id 0, as Riot's server sent it");
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(5)), "receiver @5");
        TestAssert.Equal(Killed, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(9)), "source @9");
        TestAssert.Equal(25f, BinaryPrimitives.ReadSingleLittleEndian(wire.AsSpan(13)), "gold @13");
    }

    // 150 obj_AI_Hero 0x80f590 reads the emote as a byte at 5 (CSL::GetEmote 0x8463f0; dance, taunt, laugh, joke in both clients).
    [Check("protocol.150-play-emote")]
    public static void PlayEmoteIsSixBytes()
    {
        var wire = Wire(EmotePackets.Play(Hero, ChampionEmote.Laugh))!;
        TestAssert.Equal(6, wire.Length);
        TestAssert.Equal((byte)0x41, wire[0]);
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(1)));
        TestAssert.Equal((byte)ChampionEmote.Laugh, wire[5]);
    }

    // 150 case 0x824922: x, z @5, target @13, source @17, flags @21 (category bits 0-3; the danger key's category is 5).
    [Check("protocol.150-map-ping-category")]
    public static void MapPingDangerTakesThe150Category()
    {
        var position = new Position3(100, 50, 200);
        var danger = Wire(PingPackets.MapPingNotification(Hero, position, Killed, MapPingCategory.Danger))!;
        TestAssert.Equal(22, danger.Length);
        TestAssert.Equal((byte)0x3F, danger[0]);
        TestAssert.Equal(100f, BinaryPrimitives.ReadSingleLittleEndian(danger.AsSpan(5)), "x");
        TestAssert.Equal(200f, BinaryPrimitives.ReadSingleLittleEndian(danger.AsSpan(9)), "z");
        TestAssert.Equal(Killed, BinaryPrimitives.ReadUInt32LittleEndian(danger.AsSpan(13)), "target @13");
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(danger.AsSpan(17)), "source @17");
        TestAssert.Equal((byte)(5 | 0x10 | 0x20), danger[21], "danger 1 -> 5, audio and chat bits kept");
        var plain = Wire(PingPackets.MapPingNotification(Hero, position, 0, MapPingCategory.Offense, showChat: false))!;
        TestAssert.Equal((byte)0x10, plain[21], "normal ping stays 0");
    }

    // The 150 client's request (0x54, 18 bytes, 0x98a520): the Danger key sends category 5 (0x83c3e9); the server's parser takes 132's 1.
    [Check("protocol.150-map-ping-request-category")]
    public static void MapPingRequestDangerBecomesThe132Category()
    {
        byte[] Request(byte category)
        {
            var p = new byte[18];
            p[0] = 0x54;
            BinaryPrimitives.WriteSingleLittleEndian(p.AsSpan(5), 100f);
            BinaryPrimitives.WriteSingleLittleEndian(p.AsSpan(9), 200f);
            BinaryPrimitives.WriteUInt32LittleEndian(p.AsSpan(13), Killed);
            p[17] = category;
            return Patch150Wire.FromClient(1, p);
        }

        var danger = Request(5);
        TestAssert.Equal(22, danger.Length);
        TestAssert.Equal((byte)0x5B, danger[0]);
        TestAssert.Equal((byte)1, danger[21], "150 danger 5 -> 132 danger 1");
        TestAssert.True(PingPackets.TryReadRequest(danger, out var read), "the server reads the danger ping");
        TestAssert.Equal(MapPingCategory.Danger, read.Category);
        TestAssert.Equal(200.0, read.Position.Z, "z");
        TestAssert.Equal(Killed, read.TargetNetId, "target");
        TestAssert.Equal((byte)0, Request(0)[21], "plain ping stays 0");
        TestAssert.True(PingPackets.TryReadRequest(Request(0), out _), "the server reads the plain ping");
        TestAssert.Equal((byte)5, Request(1)[21], "150 category 1 (Charge) is not read as the 132 danger");
        TestAssert.True(!PingPackets.TryReadRequest(Request(1), out _), "a 150 smart ping category is refused");
    }

    // Channel 5 has no opcode: the 150 receiver (0x8c2d67) reads the client id @0, type @4 (1 team), text @12, as 132 (0x81760a).
    [Check("protocol.150-chat-untouched")]
    public static void ChatEnvelopeKeepsItsBytes()
    {
        foreach (var clientId in new uint[] { 0, 1, 0x0C, 0x47, 0xCD })
        {
            var packet = ChatPackets.Envelope(clientId, teamChat: true, "gg"u8);
            var source = packet.Plaintext.ToArray();
            var wire = Wire(packet);
            TestAssert.True(wire is not null && wire.AsSpan().SequenceEqual(source), $"chat from client id {clientId} sent as built");
            TestAssert.True(Patch150Wire.FromClient(ChatPackets.Channel, source).AsSpan().SequenceEqual(source),
                $"chat from client id {clientId} read as sent");
        }
    }
}

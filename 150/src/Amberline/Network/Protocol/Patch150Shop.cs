namespace Amberline.Network.Protocol;

/// <summary>
/// 1.0.0.150 wire forms of the shop, ping and chat packets that differ from 1.0.0.132 in meaning, not only in layout (called by
/// <see cref="Patch150Wire"/>).
/// </summary>
public static class Patch150Shop
{
    /// <summary>BuyItemAns bit 6 of the byte at 11 in 150 (RiotZed 4.17 layouts.hpp: ITEMCALLOUT_MASK 0x40).</summary>
    public const byte ItemCalloutBit = 0x40;

    /// <summary>The 150 map ping category of the Danger key: <c>evntPlayerPingDanger</c> (0x83e292) runs 0x83c390, which pings with 5.</summary>
    public const byte DangerPingCategory150 = 5;

    /// <summary>
    /// BuyItemAns (132 0x73, 150 0x6C). 132 [netid][slot @5][item u32 @6][count @10][useOnBought @11] -> 150 [netid][item u32 @5][slot @9]
    /// [count @10][bits @11].
    /// <para>
    /// 132 handler (HeroInventory, 0x880880): places the item (0x880120), then, when @11 is not 0, uses the slot's item spell (spellbook
    /// vfunc +8, slot + 4) and sends RemoveItemReq for the slot itself (0x87f860: opcode 9, 6 bytes, sell bit clear); then it always runs
    /// the purchase callout (0x8802c0, the "BigBuy" chat line the client filters by item and HUD option).
    /// 150 handler (0x921510): places the item (0x920e40, item @5, slot @9, count @10), runs the callout (0x920fc0, "Inventory /
    /// ItemCallout" of GamePermanent.cfg, then the item's own callout flags) only when bit 6 of @11 is set, and has no use-on-buy path at
    /// all: nothing in it uses the item or asks for its removal.
    /// </para>
    /// So an ordinary purchase gets bit 6, the 132 client's unconditional callout. A useOnBought purchase (ShopService: an UsableInStore
    /// item bought with a full inventory, the elixir already applied by the server, item in the temporary slot 7) is not sent: the 150
    /// client would keep the item in slot 7 forever, since it never sends the removal the server waits for. Reconstruction: what the
    /// retail 150 server sent for such a purchase is not recovered (RiotZed 4.17 sends no BuyItemAns for it either, only a UseItemAns on
    /// its own temporary slot 9, which the 150 client cannot take on an empty slot: 0x920d41 asserts "inv.IData").
    /// </summary>
    public static byte[]? BuyItemAnswer(ReadOnlySpan<byte> p)
    {
        if (p.Length < 12) return p.ToArray();
        if (p[11] != 0) return null;
        var output = p.ToArray();
        p.Slice(6, 4).CopyTo(output.AsSpan(5));
        output[9] = p[5];
        output[11] = ItemCalloutBit;
        return output;
    }

    /// <summary>
    /// The 150 MapPing flags byte (@21 in 150, @25 in 132) of a 132 one. The bits 4-6 (play audio, show chat, throttled) keep their
    /// place (132 case 0x7fbf4e, 150 case 0x824922, both pass them to the ping routine in that order; 150 adds bit 7, play VO, left 0).
    /// The category (bits 0-3) changed: 132 has 0 normal and 1 danger (<c>evntPlayerPing</c> 0x7bc3e0 pings with 0,
    /// <c>evntPlayerPingDanger</c> 0x7bc3b0 with 1). 150 registers seven IPingCategory classes in a Loki factory (0x508fb0: 0 Command,
    /// 1 Charge, 2 Danger, 3 MIA, 4 OnMyWay, 5 GetBack, 6 ComeHere); its <c>evntPlayerPing</c> (0x83c4d0) pings with 0 and its
    /// <c>evntPlayerPingDanger</c> (0x83c390) with 5, and the ping routine (0x89f1d0) turns any category other than 0 and 5 into 0
    /// (2 into 5) when the local player's flag +0x1FC is clear. A 132 danger ping (1) therefore showed as a plain ping; it becomes 5.
    /// </summary>
    public static byte PingFlagsToClient(byte flags) =>
        (flags & 0x0F) == 1 ? (byte)((flags & 0xF0) | DangerPingCategory150) : flags;

    /// <summary>
    /// The 132 category byte (@21 of the 22-byte 132 request) of the 150 client's MapPing request (0x54, 18 bytes, sender 0x98a520:
    /// x @5, z @9, target @13, category &amp; 0xF @17). The 150 Danger key sends 5 (0x83c3e9 push 5) and the plain ping 0; the server's
    /// parser knows 0 and 1 (PingPackets.TryReadCategory), so 5 becomes 1, the inverse of <see cref="PingFlagsToClient"/>. A 150
    /// category 1 (Charge) becomes 5 so that it is not taken for the 132 danger ping; the server refuses it like 2-4 and 6. The 150
    /// client sends those only while its local flag +0x1FC is set (0x83c3bc); the only write to that flag found in the executable is
    /// the constructor's 0 (0x8a077c), and no server packet sets it.
    /// </summary>
    public static byte PingCategoryFromClient(byte category) => (category & 0x0F) switch
    {
        DangerPingCategory150 => (byte)((category & 0xF0) | 1),
        1 => (byte)((category & 0xF0) | DangerPingCategory150),
        _ => category,
    };
}

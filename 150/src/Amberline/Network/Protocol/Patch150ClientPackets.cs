using System.Buffers.Binary;

namespace Amberline.Network.Protocol;

/// <summary>
/// Client -> server packets of the 1.0.0.150 client whose layout differs from the 1.0.0.132 one the server parses (the edge
/// translation of <see cref="Patch150Wire.FromClient"/>). Evidence: the senders read in both executables ("League of Legends.exe"
/// 1.0.0.132 and 1.0.0.150, image base 0x400000), listed per packet below and in 150/tools/protocol/PROTOCOL-150.md.
/// </summary>
public static class Patch150ClientPackets
{
    /// <summary>Length of the 150 issue-order header (op, net id, order, x, z, target) before the client's path trail.</summary>
    public const int MoveOrderHeader150 = 18;

    /// <summary>Length of the 132 issue-order header (op, net id, order, x, y, z, target) the server reads.</summary>
    public const int MoveOrderHeader132 = 22;

    /// <summary>150 anti-bot data (0xDC) and its 132 number (0xED).</summary>
    public const byte AntiBot150 = 0xDC, AntiBot132 = 0xED;

    /// <summary>
    /// 150-only client packets with no 132 counterpart, renamed to server-own numbers above the 132 enum (like
    /// <see cref="ChargePackets.ClientOpcode"/> 0xF6) so they are never read as the unrelated 132 packet of the same number.
    /// 0x46 (24 bytes, 0x7fc710, its two wrappers 0x7fc7f0/0x7fc800 are the "fire" callbacks of the 150 tip events such as
    /// "ActiveAttackEnemyChampion", 0x4ff170) and 0xE7 (15 bytes, 0x968660). No server handles them; their meaning is not recovered.
    /// </summary>
    public const byte TipEvent150 = 0x46, TipEvent = 0xF7, Unknown150E7 = 0xE7, UnknownE7 = 0xF8;

    /// <summary>
    /// NPC_IssueOrderReq: 150 0x6F -> 132 0x76.
    /// <para>
    /// 132 (issue order 0x784c30): a 22-byte header in a vector (0x784f38 push 0x16), order @5, x y z @6/@10/@14 (the unit position
    /// plus the scaled direction, [esp+0x28..0x30]), target net id @18 (0x784f9c), then Actor_Common::PathToNetworkData (0x761520)
    /// appends the trail: a 4-byte header (byte 0 bit 0 a flag, cleared at 0x761555; byte 2 bits 0-6 the waypoint count,
    /// 0x76155f), the unit net id (u32), the flagged byte, the bit mask and the waypoints. Sent by
    /// NetVisibilityObject::SendVariableSizeInternal (0x4d5ff0) on channel 1.
    /// </para>
    /// <para>
    /// 150 (issue order 0x8172c0): an 18-byte header (0x817523 mov eax, 0x12), order @5 (0x81755a), x @6 ([ebx+0x2ec] + dir.x*s),
    /// z @10 ([ebx+0x2f4] + dir.z*s), no y, target net id @14 (0x817581); PathToNetworkData (0x8f0be0) appends a 1-byte header
    /// (bits 1-7 the count, bit 0 the flag, 0x8f0c57 add bl, bl), then the same net id, flagged byte, mask and waypoints (same
    /// mask size (count - 2) / 4 + 1, same 0x7f delta tests). Sent by SendVariableSizeInternal (0x4e3210) on channel 1.
    /// </para>
    /// <para>
    /// The order enum is unchanged: both issue-order routines turn 3 into 5, 2 into 6 and 10 into 11 for a pet (132 0x784fdf,
    /// 0x785008, 0x785035; 150 0x8175b9, 0x8175ed, 0x817625) and their callers pass the same constants (132 0x7b9a3f 9, 0x7ba0d8 10,
    /// 0x7ba20f 1, 0x7bcdcb 3, 0x7bd18b 2; 150 0x834d09 9, 0x8362f3 10, 0x8363b5 1, 0x83cb32 3, 0x83ce86 2). The 150 client sends no
    /// height: y is 0 (the server reads x and z only). Before this conversion z was read from the target net id and the target from
    /// the trail.
    /// </para>
    /// </summary>
    public static byte[] MoveOrder(ReadOnlySpan<byte> p)
    {
        var trail = p[MoveOrderHeader150..];
        var output = new byte[MoveOrderHeader132 + (trail.IsEmpty ? 0 : trail.Length + 3)];
        p[..10].CopyTo(output); // op, net id, order, x
        p[10..14].CopyTo(output.AsSpan(14)); // z
        p[14..18].CopyTo(output.AsSpan(18)); // target
        if (trail.IsEmpty) return output;
        // 1-byte trail header -> the 132 4-byte one: flag in byte 0 bit 0, count in byte 2.
        output[MoveOrderHeader132] = (byte)(trail[0] & 1);
        output[MoveOrderHeader132 + 2] = (byte)(trail[0] >> 1);
        trail[1..].CopyTo(output.AsSpan(MoveOrderHeader132 + 4));
        return output;
    }

    /// <summary>
    /// SynchVersion 150 0xBA (265 bytes, 0x82ecc0) -> 132 0xC6 (269, 0x803315): 132 has [op][net id][f32 clock @5][u32 @9][version
    /// @13], the f32 from the game clock (0x803360, [0xd76824] vtable +0x10) and the u32 from the network object (vtable +0x54,
    /// 0x803334); 150 dropped the f32: [op][net id][u32 @5 (vtable +0x58, 0x82ed69)][version @9]. The clock is written 0.
    /// </summary>
    public static byte[] SynchVersion(ReadOnlySpan<byte> p)
    {
        var output = new byte[p.Length + 4];
        p[..5].CopyTo(output);
        p[5..].CopyTo(output.AsSpan(9));
        return output;
    }

    /// <summary>
    /// Loading channel RequestJoinTeam 0x64: 150 sends 9 packed bytes [op][u32 @1][u32 @5] (0x854e60 and 0x8c2c90, channel 6, net
    /// object vtable +0x1c), 132 12 bytes [op][3 pad][u32 @4][u32 @8] (0x8169b0 and 0x818d35, vtable +0x2c).
    /// </summary>
    public static byte[] RequestJoinTeam(ReadOnlySpan<byte> p)
    {
        var output = new byte[12];
        output[0] = p[0];
        p[1..9].CopyTo(output.AsSpan(4));
        return output;
    }

    /// <summary>
    /// The 132 bytes of a 150 client packet this file converts, or null when <see cref="Patch150Wire.FromClient"/> keeps its own path.
    /// </summary>
    internal static byte[]? FromClient(byte channel, ReadOnlySpan<byte> p)
    {
        // Chat (channel 5, no opcode byte) is kept out of the opcode table by Patch150Wire.OutsideEnum.
        if (channel == ChatPackets.Channel) return null;
        if (channel == LeagueProtocolConstants.LoadingChannel)
            return p.Length == 9 && p[0] == 0x64 ? RequestJoinTeam(p) : null;
        switch (p[0])
        {
            case 0x6F when p.Length >= MoveOrderHeader150:
                var order = MoveOrder(p);
                order[0] = 0x76;
                return order;
            case 0xBA when p.Length >= 9:
                var version = SynchVersion(p);
                version[0] = 0xC6;
                return version;
            case AntiBot150:
                // NetApp::ClientAntiBotImpl (150 0x4bd2d0: [0xDC][net id][u8 4][u16 length][data], length + 8 bytes; 132 0x44e0a0:
                // [0xED] ... 0x409 bytes). No server reads it; only the number is translated.
                var antiBot = p.ToArray();
                antiBot[0] = AntiBot132;
                return antiBot;
            case TipEvent150:
                var tip = p.ToArray();
                tip[0] = TipEvent;
                return tip;
            case Unknown150E7:
                var unknown = p.ToArray();
                unknown[0] = UnknownE7;
                return unknown;
            default:
                return null;
        }
    }
}

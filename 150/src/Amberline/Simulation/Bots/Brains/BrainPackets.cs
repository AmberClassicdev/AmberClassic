using System.Buffers.Binary;
using Amberline.Network.Protocol;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL. A brain's acts as the plaintext of the packets the 1.0.0.132 client sends for them, so a brain seat goes through the
/// same session gate and handlers as a player's clicks (Sundial's game_brain.cpp sends each act through the bot's own session).
/// </summary>
public static class BrainPackets
{
    /// <summary>Recall's spell slot on this server (<c>SpellSystem.RecallSlot</c>; Sundial's protocol numbers it 11).</summary>
    public const int RecallSlot = 10;

    // IssueOrderReq order types the session takes for a hero (ProductionGameplayDispatcher: 2 move, 3 attack, 10 stop).
    internal const byte OrderMove = 2;
    internal const byte OrderAttack = 3;
    internal const byte OrderStop = 10;

    /// <summary>The act's payload, or null for a kind this client path does not carry yet.</summary>
    public static byte[]? Encode(uint hero, BrainAction act, Func<Core.Position2, double> height) => act.Kind switch
    {
        BrainActionKind.Move => ClientGameplayPackets.MoveOrder(hero, OrderMove, act.Point).Plaintext.ToArray(),
        BrainActionKind.Attack => ClientGameplayPackets.MoveOrder(hero, OrderAttack, act.Point, act.Target).Plaintext.ToArray(),
        BrainActionKind.Stop => ClientGameplayPackets.MoveOrder(hero, OrderStop, act.Point).Plaintext.ToArray(),
        BrainActionKind.Cast or BrainActionKind.Summoner => Cast(hero, act.Slot, act.Kind == BrainActionKind.Summoner,
            act.Point, height(act.Point), act.End, height(act.End), act.Target),
        BrainActionKind.Upgrade => [0x3E, .. BitConverter.GetBytes(hero), checked((byte)act.Slot)],
        // 1.0.0.150: the evolve key is the same request with byte 6 set (ProductionGameplayDispatcher, opcode 0x3E).
        BrainActionKind.Evolve => [0x3E, .. BitConverter.GetBytes(hero), checked((byte)act.Slot), 1],
        BrainActionKind.Buy => [0x88, .. BitConverter.GetBytes(hero), .. BitConverter.GetBytes((uint)act.Item)],
        BrainActionKind.Use => [0x3F, .. BitConverter.GetBytes(hero), .. BitConverter.GetBytes(act.Target)],
        // RemoveItemReq (0x09, 6 bytes): [0x09][hero u32][slot | 0x80 to sell] (ItemsPackets.ParseRemoveItem).
        BrainActionKind.Sell => [0x09, .. BitConverter.GetBytes(hero), checked((byte)(act.Slot | 0x80))],
        // Amber Classic: a pet order (IssueOrderReq with the pet as actor; DuelSession takes 5/6 from the pet's owner).
        BrainActionKind.Pet => ClientGameplayPackets.MoveOrder(unchecked((uint)act.Item), checked((byte)act.Slot), act.Point, act.Target).Plaintext.ToArray(),
        // 1.0.0.150: the charged cast's release (ChargePackets, as the server reads it after Patch150Wire renames the client's opcode).
        BrainActionKind.Release => ChargePackets.Build(act.Slot, released: true, (float)act.Point.X, (float)height(act.Point), (float)act.Point.Z),
        _ => null,
    };

    /// <summary>
    /// CastSpellReq (0xA3 on 1.0.0.132, 34 bytes): <c>[0xA3][caster u32][slot&lt;&lt;1 | summoner][position 3f][end 3f][target u32]</c>,
    /// the layout <c>SpellSystem.ParseCastRequest</c> reads and the opcode <c>DuelSession.DispatchGameplay</c> admits.
    /// </summary>
    public static byte[] Cast(uint caster, int slot, bool summoner, Core.Position2 position, double positionHeight,
        Core.Position2 end, double endHeight, uint target)
    {
        var payload = new byte[34];
        payload[0] = 0xA3;
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(1), caster);
        payload[5] = checked((byte)((slot << 1) | (summoner ? 1 : 0)));
        BinaryPrimitives.WriteSingleLittleEndian(payload.AsSpan(6), (float)position.X);
        BinaryPrimitives.WriteSingleLittleEndian(payload.AsSpan(10), (float)positionHeight);
        BinaryPrimitives.WriteSingleLittleEndian(payload.AsSpan(14), (float)position.Z);
        BinaryPrimitives.WriteSingleLittleEndian(payload.AsSpan(18), (float)end.X);
        BinaryPrimitives.WriteSingleLittleEndian(payload.AsSpan(22), (float)endHeight);
        BinaryPrimitives.WriteSingleLittleEndian(payload.AsSpan(26), (float)end.Z);
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(30), target);
        return payload;
    }
}

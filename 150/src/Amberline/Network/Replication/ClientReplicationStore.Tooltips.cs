using System.Buffers.Binary;
using Amberline.Network.Protocol;

namespace Amberline.Network.Replication;

/// <summary>
/// 1.0.0.150: a buff's tooltip values (ToolTipVars, 132 0x84, 150 0x7D; buff selectors are the slots below 60) go to a client when they
/// change, or again after a buff packet for that unit and slot, as Riot's did.
/// <para>
/// Evidence: two LoLReplay player replays of patch 1.0.0.150 (October 2012). A buff entry whose values equal the last ones the client got
/// for the unit and slot came 152 and 421 times after a BuffAdd2, BuffReplace, BuffRemove2 or BuffUpdateCount for that slot, and 10 and 24
/// times without one; 1 527 and 1 054 entries changed a value. A third replay (97b4…) repeats entries within one timestamp (keyframe
/// copies) and is not read here. This server's buff scripts set their tooltip values on every update, so one client got about 10 identical
/// buff entries a second (9 846 of 10 186 in a 12-minute match). The spellbook entries (slot 60 and above) keep their own rule
/// (ReplicationDelivery.IsRepeatedSpellTooltips).
/// </para>
/// </summary>
public sealed partial class ClientReplicationStore
{
    private const byte ToolTipVarsOpcode = 0x84;
    private const int ToolTipEntry = 17;

    private readonly Dictionary<(uint Unit, byte Slot), UInt128> _buffTooltips = new();

    /// <summary>Buff tooltip entries left out because the client already held their values.</summary>
    public long RepeatedBuffTooltips { get; private set; }

    /// <summary>The packet without the buff entries the client holds; null when nothing is left.</summary>
    private PlaintextPacket? WithoutRepeatedBuffTooltips(PlaintextPacket packet, ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 7) return packet;
        var count = BinaryPrimitives.ReadUInt16LittleEndian(bytes[5..]);
        if (bytes.Length != 7 + ToolTipEntry * count) return packet;
        Span<bool> keep = count <= 64 ? stackalloc bool[count] : new bool[count];
        var kept = 0;
        for (var index = 0; index < count; index++)
        {
            var entry = bytes.Slice(7 + ToolTipEntry * index, ToolTipEntry);
            var slot = entry[4];
            if (slot >= SpellPackets.MaxBuffTooltipSlots)
            {
                keep[index] = true;
                kept++;
                continue;
            }
            var key = (BinaryPrimitives.ReadUInt32LittleEndian(entry), slot);
            var values = new UInt128(BinaryPrimitives.ReadUInt32LittleEndian(entry[13..]), BinaryPrimitives.ReadUInt64LittleEndian(entry[5..]));
            if (_buffTooltips.TryGetValue(key, out var held) && held == values)
            {
                RepeatedBuffTooltips++;
                continue;
            }
            _buffTooltips[key] = values;
            keep[index] = true;
            kept++;
        }
        if (kept == count) return packet;
        if (kept == 0) return null;
        var output = new byte[7 + ToolTipEntry * kept];
        bytes[..5].CopyTo(output);
        BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(5), (ushort)kept);
        var at = 7;
        for (var index = 0; index < count; index++)
        {
            if (!keep[index]) continue;
            bytes.Slice(7 + ToolTipEntry * index, ToolTipEntry).CopyTo(output.AsSpan(at));
            at += ToolTipEntry;
        }
        return ProtocolEncoding.Packet(packet.Channel, output, packet.Encrypt, packet.Reliability, [.. packet.EntityReferences]);
    }

    /// <summary>A buff packet (add, replace, remove, count: holder at 1, slot at 5): the slot's next tooltip values go out again.</summary>
    private void NoteBuffPacket(ReadOnlySpan<byte> bytes)
    {
        if (_buffTooltips.Count == 0 || bytes.Length < 6) return;
        _buffTooltips.Remove((BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]), bytes[5]));
    }
}

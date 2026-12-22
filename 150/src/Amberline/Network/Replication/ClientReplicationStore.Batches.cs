using System.Buffers.Binary;
using System.Numerics;
using Amberline.Network.Protocol;

namespace Amberline.Network.Replication;

/// <summary>
/// 1.0.0.150: the replication blocks of one client, gathered into one packet per period as Riot's server sent them.
/// <para>
/// The three LoLReplay player replays of patch 1.0.0.150 (October 2012) carry one OnReplication (150 0xC1) about every 0.13 s
/// (0.106 to 0.147 s apart), each naming every unit whose fields changed since the last one (3.5 units on average). This server
/// builds one block per unit and per change (about 37 a second for one client in a 12-minute match). The blocks this store let
/// through (<see cref="Process"/>) are held here and sent as one packet per <see cref="BatchInterval"/> of game time; two blocks for the
/// same unit become one entry, the later value of a field winning. The packet's sync id is the highest of the blocks it gathers; the
/// 150 layer (Patch150Units.NextSync) raises it above every id already issued for its units, so the client still applies it.
/// </para>
/// <para>
/// A held block for a unit the client is about to create anew would reach the new object after its creation, so a creation of a held
/// unit sends the held packet first. Riot sent 0xC1 unsequenced on its own channel (4), so its client already took a block after any
/// other packet of the same moment; the batch goes the same way.
/// </para>
/// </summary>
public sealed partial class ClientReplicationStore
{
    /// <summary>Game time between two replication packets; 0 sends every block when it comes.</summary>
    public double BatchInterval { get; set; } = 0.125;

    // A packet stays well under one ENet datagram (MTU 1400 less the ENet and cipher headers), as Riot's did (largest seen: 868 bytes).
    private const int BatchBytes = 1000;

    private readonly Dictionary<uint, HeldUnit> _held = new();
    private readonly List<uint> _heldOrder = new();
    private readonly HashSet<LeaguePacketEntityReference> _heldReferences = new();
    private byte _heldChannel;
    private bool _heldEncrypt;
    private uint _heldSync;
    private double _lastBatch = double.NegativeInfinity;
    private bool _sendHeldFirst;

    /// <summary>Replication packets held for a batch, and the batch packets sent in their place.</summary>
    public long HeldBlocks { get; private set; }

    public long BatchPackets { get; private set; }

    /// <summary>
    /// What to send now for a packet <see cref="Process"/> let through: nothing when it is a replication block held for the next
    /// batch, otherwise the packet, after the held batch when it must go first. <paramref name="hold"/> false (a client still loading
    /// or reconnecting) sends the held blocks and the packet at once.
    /// </summary>
    public IReadOnlyList<PlaintextPacket> Batch(PlaintextPacket packet, bool hold = true)
    {
        ArgumentNullException.ThrowIfNull(packet);
        if (hold && BatchInterval > 0 && Hold(packet)) return [];
        if (hold && HoldRoute(packet)) return [];
        // Any other packet: the routes held before it go first, so nothing is reordered around them.
        var routes = DrainRoutes();
        NoteTeleport(packet.Plaintext.Span);
        if (_held.Count == 0 || hold && !_sendHeldFirst)
        {
            _sendHeldFirst = false;
            if (routes.Count == 0) return [packet];
            return [.. routes, packet];
        }
        _sendHeldFirst = false;
        var output = new List<PlaintextPacket>();
        output.AddRange(routes);
        output.AddRange(Drain());
        output.Add(packet);
        return output;
    }

    /// <summary>
    /// After a simulation step: the routes held since the last packet, and the held blocks when a period has passed since the last
    /// replication packet (or always, with <paramref name="force"/>).
    /// </summary>
    public IReadOnlyList<PlaintextPacket> TakeBatch(double now, bool force = false)
    {
        _routeClock = now;
        var routes = DrainRoutes();
        if (!force && now - _lastBatch < BatchInterval - 1e-6) return routes;
        _lastBatch = now;
        if (_held.Count == 0) return routes;
        var output = new List<PlaintextPacket>(routes);
        output.AddRange(Drain());
        return output;
    }

    /// <summary>The routes held since the last packet, for one that leaves between two steps (ReplicationDelivery.SendClickRoute).</summary>
    public IReadOnlyList<PlaintextPacket> TakeRoutes() => DrainRoutes();

    private void ClearBatch()
    {
        _routes.Clear();
        _routeSync = 0;
        _teleports.Clear();
        _held.Clear();
        _heldOrder.Clear();
        _heldReferences.Clear();
        _heldSync = 0;
        _lastBatch = double.NegativeInfinity;
        _sendHeldFirst = false;
    }

    private void NoteCreation(uint netId)
    {
        if (_held.ContainsKey(netId)) _sendHeldFirst = true;
    }

    private bool Hold(PlaintextPacket packet)
    {
        var bytes = packet.Plaintext.Span;
        if (bytes.Length < 10 || bytes[0] != ReplicationOpcode || packet.Reliability != LeaguePacketReliability.Reliable) return false;
        if (_held.Count > 0 && (packet.Channel != _heldChannel || packet.Encrypt != _heldEncrypt)) return false;
        // Parsed in full before anything is kept, so a block this store cannot read goes out as it is.
        var count = bytes[9];
        var entries = new List<(uint NetId, byte SetMaps, int At)>(count);
        var offset = 10;
        for (var entry = 0; entry < count; entry++)
        {
            if (offset + 5 > bytes.Length) return false;
            var setMaps = bytes[offset];
            if ((setMaps & 0xE0) != 0) return false;
            entries.Add((BinaryPrimitives.ReadUInt32LittleEndian(bytes[(offset + 1)..]), setMaps, offset + 5));
            offset += 5;
            for (var registry = 0; registry < Registries; registry++)
            {
                if ((setMaps & (1 << registry)) == 0) continue;
                if (offset + 4 > bytes.Length) return false;
                offset += 4 + 4 * BitOperations.PopCount(BinaryPrimitives.ReadUInt32LittleEndian(bytes[offset..]));
            }
        }
        if (offset != bytes.Length || entries.Count == 0) return false;

        if (_held.Count == 0)
        {
            _heldChannel = packet.Channel;
            _heldEncrypt = packet.Encrypt;
        }
        _heldSync = Math.Max(_heldSync, BinaryPrimitives.ReadUInt32LittleEndian(bytes[5..]));
        foreach (var reference in packet.EntityReferences) _heldReferences.Add(reference);
        foreach (var (netId, setMaps, at) in entries)
        {
            if (!_held.TryGetValue(netId, out var unit))
            {
                _held[netId] = unit = new HeldUnit();
                _heldOrder.Add(netId);
            }
            var cursor = at;
            for (var registry = 0; registry < Registries; registry++)
            {
                if ((setMaps & (1 << registry)) == 0) continue;
                var mask = BinaryPrimitives.ReadUInt32LittleEndian(bytes[cursor..]);
                cursor += 4;
                for (var bit = 0; bit < 32; bit++)
                {
                    if ((mask & (1u << bit)) == 0) continue;
                    unit.Values[registry * 32 + bit] = BinaryPrimitives.ReadUInt32LittleEndian(bytes[cursor..]);
                    cursor += 4;
                }
                unit.Masks[registry] |= mask;
            }
        }
        HeldBlocks++;
        return true;
    }

    private List<PlaintextPacket> Drain()
    {
        var packets = new List<PlaintextPacket>(1);
        var output = new List<byte>(BatchBytes);
        var entries = 0;
        foreach (var netId in _heldOrder)
        {
            var unit = _held[netId];
            MarkUnconfirmed(netId, unit);
            var length = 5;
            byte setMaps = 0;
            for (var registry = 0; registry < Registries; registry++)
            {
                if (unit.Masks[registry] == 0) continue;
                setMaps |= (byte)(1 << registry);
                length += 4 + 4 * BitOperations.PopCount(unit.Masks[registry]);
            }
            if (setMaps == 0) continue;
            if (entries > 0 && (entries == byte.MaxValue || output.Count + length > BatchBytes))
            {
                packets.Add(Finish(output, entries));
                output.Clear();
                entries = 0;
            }
            if (entries == 0)
            {
                output.Add(ReplicationOpcode);
                Add(output, 0u);
                Add(output, _heldSync);
                output.Add(0);
            }
            output.Add(setMaps);
            Add(output, netId);
            for (var registry = 0; registry < Registries; registry++)
            {
                var mask = unit.Masks[registry];
                if (mask == 0) continue;
                Add(output, mask);
                for (var bit = 0; bit < 32; bit++)
                    if ((mask & (1u << bit)) != 0) Add(output, unit.Values[registry * 32 + bit]);
            }
            entries++;
        }
        if (entries > 0) packets.Add(Finish(output, entries));
        BatchPackets += packets.Count;
        _held.Clear();
        _heldOrder.Clear();
        _heldReferences.Clear();
        _heldSync = 0;
        return packets;
    }

    // The batch goes unsequenced, without acknowledgement: a lost one left a field the client never got as "already there" for good
    // (a slot BBSealSpellSlot sealed then unsealed stayed greyed on the client until the next seal or a reconnect: Garen's Decisive
    // Strike, Discord report of 20 December 2026). Each field a batch carries with a new value is sent once more by the next block that
    // carries it (a hero's stat block comes every second), so one lost packet no longer leaves a stale field.
    private void MarkUnconfirmed(uint netId, HeldUnit held)
    {
        if (!_units.TryGetValue(netId, out var unit)) return;
        for (var registry = 0; registry < Registries; registry++)
        {
            unit.Unconfirmed[registry] |= held.Masks[registry] & ~unit.Repeat[registry];
            unit.Repeat[registry] &= ~held.Masks[registry];
        }
    }

    private PlaintextPacket Finish(List<byte> output, int entries)
    {
        output[9] = (byte)entries;
        // Riot's replays: every 0xC1 came on channel 4, unsequenced (ENet command 9), without acknowledgement. A late one is dropped by
        // the client's sync id gate. A lost one: its new values go out once more with the next block that carries them (MarkUnconfirmed).
        return ProtocolEncoding.Packet(LeagueProtocolConstants.LowPriorityChannel, output.ToArray(), _heldEncrypt,
            LeaguePacketReliability.Unsequenced, [.. _heldReferences]);
    }

    private static void Add(List<byte> output, uint value)
    {
        output.Add((byte)value);
        output.Add((byte)(value >> 8));
        output.Add((byte)(value >> 16));
        output.Add((byte)(value >> 24));
    }

    private sealed class HeldUnit
    {
        public readonly uint[] Masks = new uint[Registries];
        public readonly uint[] Values = new uint[Registries * 32];
    }
}

using System.Buffers.Binary;
using System.Numerics;

namespace Amberline.Network.Protocol;

/// <summary>
/// One 0xCD packet carrying several units, as retail 1.0.0.132 sent them: in the recordings (analyses/replays-132) a client got at most
/// one 0xCD per turn of a timer (130 ms apart, median), with up to 18 units in it, about 5.6 a second over a 33-minute game, all under one sync id. Layout: 0xCD,
/// u32 0, u32 sync id, u8 entry count, then per entry the registry byte (bit n: registry n of 5), the net id, and per registry its
/// u32 field mask and one 4-byte value per mask bit. The client applies a registry of an entry only if the sync id is above the one it
/// holds for that unit and registry, so a group needs a sync id above everything this client was sent before
/// (<see cref="NextSyncId"/>).
/// </summary>
public sealed class ReplicationGroup
{
    public const byte Opcode = 0xCD;
    public const int Registries = 5;
    private const int HeaderLength = 10;

    /// <summary>
    /// Retail's groups stayed within one datagram; this one is sent before it grows past this. 1.0.0.132 replays (31 games):
    /// the largest retail 0xCD group was 749 bytes. That is the largest one seen, not a known retail rule.
    /// </summary>
    public const int MaxBytes = 749;

    public const int MaxEntries = byte.MaxValue;

    private readonly Dictionary<uint, Entry> _entries = new();

    public int Count => _entries.Count;

    public bool Contains(uint netId) => _entries.ContainsKey(netId);

    public int Bytes { get; private set; } = HeaderLength;

    /// <summary>The highest sync id of the blocks merged in.</summary>
    public uint HighestSyncId { get; private set; }

    /// <summary>
    /// Merges every entry of a 0xCD packet: a unit already in the group keeps its place and takes the newer value of each field.
    /// False (nothing merged) when the packet does not parse as a 0xCD.
    /// </summary>
    public bool TryAdd(ReadOnlySpan<byte> packet)
    {
        var parsed = Parse(packet);
        if (parsed is null) return false;
        HighestSyncId = Math.Max(HighestSyncId, BinaryPrimitives.ReadUInt32LittleEndian(packet[5..]));
        foreach (var entry in parsed)
        {
            if (_entries.TryGetValue(entry.NetId, out var held))
            {
                Bytes -= held.Length;
                held.Merge(entry);
                Bytes += held.Length;
            }
            else
            {
                _entries[entry.NetId] = entry;
                Bytes += entry.Length;
            }
        }
        return true;
    }

    /// <summary>The bytes the entries of <paramref name="packet"/> would add at most (as if none of its units were in the group).</summary>
    public static int AddedBytes(ReadOnlySpan<byte> packet) => Math.Max(0, packet.Length - HeaderLength);

    public byte[] Encode(uint syncId)
    {
        if (_entries.Count is 0 or > MaxEntries) throw new InvalidOperationException("A group carries 1 to 255 units.");
        var output = new byte[Bytes];
        output[0] = Opcode;
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(5), syncId);
        output[9] = (byte)_entries.Count;
        var offset = HeaderLength;
        foreach (var entry in _entries.Values) offset = entry.Write(output, offset);
        return output;
    }

    /// <summary>The next sync id of one client's 0xCD stream: above the last one sent, and never below the block's own.</summary>
    public static uint NextSyncId(uint last, uint blockSyncId) => Math.Max(checked(last + 1), blockSyncId);

    /// <summary>The packet with its sync id replaced.</summary>
    public static byte[] WithSyncId(ReadOnlySpan<byte> packet, uint syncId)
    {
        var output = packet.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(5), syncId);
        return output;
    }

    public static uint SyncIdOf(ReadOnlySpan<byte> packet) => BinaryPrimitives.ReadUInt32LittleEndian(packet[5..]);

    private static List<Entry>? Parse(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < HeaderLength || packet[0] != Opcode) return null;
        var count = packet[9];
        var offset = HeaderLength;
        var entries = new List<Entry>(count);
        for (var index = 0; index < count; index++)
        {
            if (offset + 5 > packet.Length) return null;
            var setMaps = packet[offset];
            if (setMaps >> Registries != 0) return null;
            var entry = new Entry(BinaryPrimitives.ReadUInt32LittleEndian(packet[(offset + 1)..]));
            offset += 5;
            for (var registry = 0; registry < Registries; registry++)
            {
                if ((setMaps & (1 << registry)) == 0) continue;
                if (offset + 4 > packet.Length) return null;
                var mask = BinaryPrimitives.ReadUInt32LittleEndian(packet[offset..]);
                offset += 4;
                if (offset + 4 * BitOperations.PopCount(mask) > packet.Length) return null;
                for (var bit = 0; bit < 32; bit++)
                {
                    if ((mask & (1u << bit)) == 0) continue;
                    entry.Set(registry, bit, BinaryPrimitives.ReadUInt32LittleEndian(packet[offset..]));
                    offset += 4;
                }
            }
            entries.Add(entry);
        }
        return offset == packet.Length ? entries : null;
    }

    private sealed class Entry(uint netId)
    {
        private readonly uint[] _masks = new uint[Registries];
        private readonly uint[]?[] _values = new uint[]?[Registries];

        public uint NetId { get; } = netId;

        public int Length
        {
            get
            {
                var length = 5;
                foreach (var mask in _masks)
                    if (mask != 0) length += 4 + 4 * BitOperations.PopCount(mask);
                return length;
            }
        }

        public void Set(int registry, int bit, uint value)
        {
            _masks[registry] |= 1u << bit;
            (_values[registry] ??= new uint[32])[bit] = value;
        }

        public void Merge(Entry newer)
        {
            for (var registry = 0; registry < Registries; registry++)
                for (var bit = 0; bit < 32; bit++)
                    if ((newer._masks[registry] & (1u << bit)) != 0) Set(registry, bit, newer._values[registry]![bit]);
        }

        public int Write(byte[] output, int offset)
        {
            byte setMaps = 0;
            for (var registry = 0; registry < Registries; registry++)
                if (_masks[registry] != 0) setMaps |= (byte)(1 << registry);
            output[offset] = setMaps;
            BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(offset + 1), NetId);
            offset += 5;
            for (var registry = 0; registry < Registries; registry++)
            {
                var mask = _masks[registry];
                if (mask == 0) continue;
                BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(offset), mask);
                offset += 4;
                for (var bit = 0; bit < 32; bit++)
                {
                    if ((mask & (1u << bit)) == 0) continue;
                    BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(offset), _values[registry]![bit]);
                    offset += 4;
                }
            }
            return offset;
        }
    }
}

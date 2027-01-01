using System.Buffers.Binary;
using Amberline.Network.Protocol;
using Amberline.Simulation.Combat;

namespace Amberline.Tests.Network;

public static class DeathRecapChecks
{
    [Check("death-recap.packet-layout")]
    public static void PacketLayoutUsesTheDamageGivenRecord()
    {
        var origin = DeathRecapOrigin.BasicAttack(0, DeathRecapSourceType.Hero);
        var record = new DeathRecapRecord(7.5, 2, 1, 42.0, 0.0, 0.0, origin);
        // playtest B4 #16, 27 Sept 2026: shipped Game.cfg 15 s
        var snapshot = new DeathRecapSnapshot(1, 2, 1, 15.0,
            DeathRecapSourceType.Hero, new[] { record });
        var packet = CombatPackets.DeathRecap(snapshot, snapshot.Records);
        var bytes = packet.Plaintext.Span;

        TestAssert.Equal(0x19 + 0x2F, bytes.Length);
        TestAssert.Equal((byte)0x24, bytes[0]);
        TestAssert.Equal(2u, BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]));
        TestAssert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(bytes[5..]));
        TestAssert.Equal(15.0f, BitConverter.ToSingle(bytes[9..]));
        TestAssert.Equal(0, bytes[0x0D] & 0xF0);
        TestAssert.Equal(47, BinaryPrimitives.ReadInt32LittleEndian(bytes[0x11..]));
        TestAssert.Equal(1, BinaryPrimitives.ReadInt32LittleEndian(bytes[0x15..]));

        const int row = 0x19;
        // Batch 859: the line's OnDamageGiven (126: 11, 132: 14; protocol.132-world-event-ids names the 132 one).
        TestAssert.Equal(CombatPackets.DamageGivenEvent, bytes[row + 6]);
        TestAssert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(bytes[(row + 7)..]));
        TestAssert.Equal(2u, BinaryPrimitives.ReadUInt32LittleEndian(bytes[(row + 11)..]));
        TestAssert.Near(42.0, BitConverter.ToSingle(bytes[(row + 15)..]), 1e-6);
        TestAssert.Equal(4u, BinaryPrimitives.ReadUInt32LittleEndian(bytes[(row + 43)..]));
    }

    [Check("death-recap.history-window-cap")]
    public static void HistoryWindowFollowsTheHitsAndEndsAtSixtyRows()
    {
        // Riot's 1.0.0.150/151 recaps: 15 s, and each hit or heal inside the reach takes it 5 s further back.
        var plain = DeathRecapOrigin.BasicAttack(1, DeathRecapSourceType.Hero);
        var spell = plain with { SourceScriptNameHash = 7, Resolved = true };
        DeathRecapRecord Hit(double at) => new(at, 2, 1, 1.0, 0.0, 0.0, plain);
        DeathRecapRecord Buff(double at, uint hash) => new(at, 2, 1, 0.0, 0.0, 0.0, spell with { SourceScriptNameHash = hash }, Event: DeathRecapEvent.Buff);

        var history = new DeathRecapHistory();
        foreach (var at in new[] { 78.0, 84.0, 88.0, 100.0 }) history.Add(Hit(at), at);
        history.Add(Buff(80.0, 20), 80.0);
        history.Add(Buff(83.5, 21), 83.5);
        history.Add(new DeathRecapRecord(99.0, 2, 1, 0.0, 0.0, 0.0, spell, Event: DeathRecapEvent.Heal, Healed: 30.0), 99.0);
        var (window, rows) = history.Snapshot(100.0);
        // 88 is 12 s old and reaches 17 s back: 84 counts and reaches 21 s back, so the buff of 80 is a row; the hit of 78 is out of reach.
        TestAssert.Near(16.0, window, 1e-9);
        TestAssert.Equal(4, rows.Count);
        TestAssert.Equal(100.0, rows[0].Timestamp, "the newest row first");
        TestAssert.Near(3.0, rows[0].PhysicalDamage, 1e-9, "one row per source, with the sum of its hits");
        TestAssert.Equal(DeathRecapEvent.Heal, rows[1].Event);
        TestAssert.Equal(20u, rows[3].Origin.SourceScriptNameHash);

        var edge = new DeathRecapHistory();
        edge.Add(Hit(100.0), 100.0);
        TestAssert.Equal(1, edge.Snapshot(115.0).Rows.Count, "the minimum includes its exact boundary");
        TestAssert.Equal(0, edge.Snapshot(115.001).Rows.Count);

        var many = new DeathRecapHistory();
        for (uint index = 0; index < 70; index++) many.Add(Buff(100.0 + index * 0.1, 100 + index), 107.0);
        many.Add(Hit(99.0), 107.0);
        var cut = many.Snapshot(107.0);
        TestAssert.Equal(60, cut.Rows.Count, "Riot's recaps end at sixty rows");
        TestAssert.Equal(169u, cut.Rows[0].Origin.SourceScriptNameHash);
        TestAssert.Equal(0.0, cut.Window);
    }

    [Check("death-recap.buff-and-heal-rows-on-the-wire")]
    public static void BuffAndHealRowsHaveRiotsLayout()
    {
        // 1.0.0.150 (Riot's recaps, packet 0x21): a hit is event 15 in 42 bytes, a buff event 42 in 30, a heal event 41 in 34.
        var origin = new DeathRecapOrigin(DeathRecapEventSource.Buff, DeathRecapEventSource.Item, 0x11223344, 0x55667788, 9, 1,
            DeathRecapSourceType.Pet, 3, Resolved: true);
        var rows = new[]
        {
            new DeathRecapRecord(9.0, 2, 5, 1.0, 2.0, 3.0, origin),
            new DeathRecapRecord(8.0, 2, 6, 0.0, 0.0, 0.0, origin, Event: DeathRecapEvent.Buff),
            new DeathRecapRecord(7.0, 2, 7, 0.0, 0.0, 0.0, origin, Event: DeathRecapEvent.Heal, Healed: 45.0),
        };
        var snapshot = new DeathRecapSnapshot(1, 2, 1, 16.5, DeathRecapSourceType.Hero, rows);
        var bytes = Patch150Wire.ToClient(3, CombatPackets.DeathRecap(snapshot, rows).Plaintext.Span)!.AsSpan();
        TestAssert.Equal((byte)0x21, bytes[0]);
        TestAssert.Equal(16.5f, BitConverter.ToSingle(bytes[9..]));
        TestAssert.Equal(42 + 30 + 34, BinaryPrimitives.ReadInt32LittleEndian(bytes[0xE..]));
        TestAssert.Equal(3, BinaryPrimitives.ReadInt32LittleEndian(bytes[0x12..]));
        TestAssert.Equal(0x16 + 42 + 30 + 34, bytes.Length);
        var at = 0x16;
        foreach (var (row, id, amounts) in new[] { (rows[0], 15, 3), (rows[1], 42, 0), (rows[2], 41, 1) })
        {
            TestAssert.Equal((float)row.Timestamp, BitConverter.ToSingle(bytes[at..]));
            TestAssert.Equal((ushort)1, BinaryPrimitives.ReadUInt16LittleEndian(bytes[(at + 4)..]));
            TestAssert.Equal((byte)id, bytes[at + 6]);
            TestAssert.Equal(row.AttackerNetId, BinaryPrimitives.ReadUInt32LittleEndian(bytes[(at + 7)..]));
            TestAssert.Equal(2u, BinaryPrimitives.ReadUInt32LittleEndian(bytes[(at + 11)..]));
            if (amounts == 1) TestAssert.Equal(45.0f, BitConverter.ToSingle(bytes[(at + 15)..]));
            var tail = at + 15 + amounts * 4;
            TestAssert.Equal((byte)2, bytes[tail]);
            TestAssert.Equal(0x11223344u, BinaryPrimitives.ReadUInt32LittleEndian(bytes[(tail + 1)..]));
            TestAssert.Equal(0x55667788u, BinaryPrimitives.ReadUInt32LittleEndian(bytes[(tail + 5)..]));
            TestAssert.Equal(9u, BinaryPrimitives.ReadUInt32LittleEndian(bytes[(tail + 9)..]));
            TestAssert.Equal((ushort)(1 | 1 << 4 | 3 << 8 | 3 << 12), BinaryPrimitives.ReadUInt16LittleEndian(bytes[(tail + 13)..]));
            at = tail + 15;
        }
    }

    [Check("death-recap.packet-rejects-unsafe-records")]
    public static void PacketRejectsUnsafeRecords()
    {
        var origin = DeathRecapOrigin.BasicAttack(0, DeathRecapSourceType.Hero);
        // playtest B4 #16, 27 Sept 2026: shipped Game.cfg 15 s
        var snapshot = new DeathRecapSnapshot(1, 2, 1, 15.0,
            DeathRecapSourceType.Hero, Array.Empty<DeathRecapRecord>());
        AssertThrows(() => CombatPackets.DeathRecap(snapshot,
            new[] { new DeathRecapRecord(1.0, 99, 1, 1.0, 0.0, 0.0, origin) }));
        AssertThrows(() => CombatPackets.DeathRecap(snapshot,
            new[] { new DeathRecapRecord(1.0, 2, 0, 1.0, 0.0, 0.0, origin) }));
        AssertThrows(() => CombatPackets.DeathRecap(snapshot,
            new[] { new DeathRecapRecord(1.0, 2, 1, double.NaN, 0.0, 0.0, origin) }));
        AssertThrows(() => CombatPackets.DeathRecap(snapshot,
            new[] { new DeathRecapRecord(1.0, 2, 1, 0.0, 0.0, 0.0, origin) }));
        var unsafeOrigin = origin with { ParentScriptNameHash = 0x1234 };
        AssertThrows(() => CombatPackets.DeathRecap(snapshot,
            new[] { new DeathRecapRecord(1.0, 2, 1, 1.0, 0.0, 0.0, unsafeOrigin) }));
    }

    private static void AssertThrows(Action action)
    {
        try
        {
            action();
            throw new InvalidOperationException("Expected death recap validation to throw.");
        }
        catch (ArgumentException)
        {
        }
    }
}

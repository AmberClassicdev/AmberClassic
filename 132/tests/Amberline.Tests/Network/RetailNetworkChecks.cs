using Amberline.Core;
using System.Buffers.Binary;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;

namespace Amberline.Tests.Network;

/// <summary>
/// The 1.0.0.132 retail network shape (<see cref="PacketBatch"/>, <see cref="RetailNetwork"/>), against batches recorded from retail
/// (LOLReplay, archive.org lrpkts_420.7z, client MD5 d00b5d31…). The replay check over 12 recordings re-encoded all 261 461 batches
/// byte for byte with this layout (project files, analyses/replays-132).
/// </summary>
public static class RetailNetworkChecks
{
    // Two batches as retail sent them on channel 3 (decrypted), the first from replay 00ced157 at the start of a game: four 0x1F buff
    // packets on neighbouring net ids (same opcode, one-byte steps); the second mixes a new opcode, whole net ids and a payload past 62
    // bytes (the extra length byte).
    private const string SameOpcodeSteps =
        "ff04131f1e00004003010033933f000000001f0000403b0204010033933f000000001f0000403b0102010033933f000000001f0000403b0105010033933f000000001f000040";
    private const string MixedEntries =
        "ff03053a7d0000400302fc8d000000004401d239230720000000000045707a00011d000040209500401d00004054065c402d423df354065c402d423df354065c402d423df30000000000000000000000000020a83e";

    [Check("network.retail-batch-reencodes-recorded-batches")]
    public static void RecordedBatchesRoundTrip()
    {
        foreach (var hex in new[] { SameOpcodeSteps, MixedEntries })
        {
            var recorded = Convert.FromHexString(hex);
            var packets = PacketBatch.Decode(recorded);
            TestAssert.True(packets is not null, "a recorded batch decodes with nothing left over");
            TestAssert.Equal(recorded[1], (byte)packets!.Count);
            TestAssert.Equal(hex, Convert.ToHexString(PacketBatch.Encode(packets)).ToLowerInvariant(), "re-encoded byte for byte");
            var length = 2 + PacketBatch.EntryLength(packets[0], default, first: true);
            for (var index = 1; index < packets.Count; index++)
                length += PacketBatch.EntryLength(packets[index], packets[index - 1], first: false);
            TestAssert.Equal(recorded.Length, length, "EntryLength sums to the batch length");
        }
        var first = PacketBatch.Decode(Convert.FromHexString(SameOpcodeSteps))!;
        TestAssert.Equal(0x40000020u, BinaryPrimitives.ReadUInt32LittleEndian(first[1].AsSpan(1)), "a +2 step from 0x4000001E");
    }

    [Check("network.retail-batch-round-trips-random-packets")]
    public static void RandomPacketsRoundTrip()
    {
        var random = new Random(132);
        for (var trial = 0; trial < 500; trial++)
        {
            var count = random.Next(2, 40);
            var packets = new List<byte[]>();
            uint netId = 0x40000000u + (uint)random.Next(1, 5000);
            for (var index = 0; index < count; index++)
            {
                var packet = new byte[random.Next(5, 256)];
                random.NextBytes(packet);
                packet[0] = random.Next(3) == 0 ? (byte)random.Next(0, 0xFF) : (byte)0x1F;
                // Steps around the one-byte limit, including -128 and +128, which retail wrote as whole ids.
                netId = random.Next(4) switch
                {
                    0 => netId,
                    1 => unchecked(netId + (uint)random.Next(-130, 131)),
                    2 => (uint)random.Next(),
                    _ => unchecked(netId + (uint)(random.Next(2) == 0 ? -128 : 128)),
                };
                BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(1), netId);
                packets.Add(packet);
            }
            var batch = PacketBatch.Encode(packets);
            var decoded = PacketBatch.Decode(batch);
            TestAssert.True(decoded is not null && decoded.Count == count, $"trial {trial}: decodes");
            for (var index = 0; index < count; index++)
                TestAssert.True(decoded![index].AsSpan().SequenceEqual(packets[index]), $"trial {trial}: packet {index}");
        }
    }

    [Check("network.retail-batch-cipher-leaves-the-tail-plain")]
    public static void BatchCipherHasNoPadding()
    {
        var cipher = LegacyBlowfish.CreateDefault();
        var plaintext = Convert.FromHexString(MixedEntries); // 85 bytes: 80 ciphered, 5 plain
        var wire = PacketBatch.Cipher(plaintext, cipher);
        TestAssert.Equal(plaintext.Length, wire.Length, "no padding");
        TestAssert.True(wire.AsSpan(80).SequenceEqual(plaintext.AsSpan(80)), "the tail stays plain");
        TestAssert.True(cipher.Decrypt(wire.AsSpan(0, 80)).AsSpan().SequenceEqual(plaintext.AsSpan(0, 80)), "the blocks decrypt back");
    }

    [Check("network.retail-batch-takes-the-short-plain-packets")]
    public static void ShortPlainPacketsAreBatched()
    {
        // Retail's batches carried 0x66, 0x12 and 0x60 (39 recordings, never alone): they wait in the batch behind what was queued before
        // them, so none of them can overtake a creation.
        foreach (var packet in new[]
                 {
                     SpawnPackets.StartSpawn(), SpawnPackets.EndSpawn(), SpawnPackets.StartGame(),
                     SpawnPackets.SwitchNexusesToIdleParticles(), SpellPackets.DestroyMissile(0x40000020),
                 })
        {
            TestAssert.True(!packet.Encrypt && packet.Plaintext.Length < 8, $"0x{packet.Plaintext.Span[0]:X2} is short and not ciphered");
            TestAssert.True(PacketBatch.Batches(packet), $"0x{packet.Plaintext.Span[0]:X2} goes in the batch");
        }
        var batch = PacketBatch.Decode(PacketBatch.Encode([
            SpawnPackets.GameClock(1f).Plaintext.ToArray(), SpawnPackets.EndSpawn().Plaintext.ToArray()]))!;
        TestAssert.Equal(2, batch.Count);
        TestAssert.True(batch[1].AsSpan().SequenceEqual(SpawnPackets.EndSpawn().Plaintext.Span), "EndSpawn comes out of the batch whole");

        var plainBlock = new PlaintextPacket(PacketBatch.Channel, new byte[9], false, LeaguePacketReliability.Reliable);
        TestAssert.True(!PacketBatch.Batches(plainBlock), "a plain packet of a cipher block or more is sent as it is");
        var route = new PlaintextPacket(LeagueProtocolConstants.LowPriorityChannel, new byte[9], true, LeaguePacketReliability.Reliable);
        TestAssert.True(!PacketBatch.Batches(route), "only channel 3");
        var large = new PlaintextPacket(PacketBatch.Channel, new byte[256], true, LeaguePacketReliability.Reliable);
        TestAssert.True(!PacketBatch.Batches(large), "a packet past 255 bytes goes alone, as retail");
    }

    [Check("network.retail-batch-closes-at-512-bytes")]
    public static void BatchClosesAtRetailSize()
    {
        // Recorded: the bytes so far plus the next packet's whole length stay at 511 or less; at 512 the packet opens the next batch.
        TestAssert.True(PacketBatch.Fits(488, 23), "488 + 23 = 511: added");
        TestAssert.True(!PacketBatch.Fits(489, 23), "489 + 23 = 512: the next batch");
        // The largest batch this rule allows is the largest recorded one, 513 bytes: a batch at 280 takes a 231-byte packet of another
        // opcode on a far net id, whose entry costs 233.
        var packets = new List<byte[]> { Packet(0x1D, 0x40000001, 250) };
        var bytes = 2 + PacketBatch.EntryLength(packets[0], default, first: true);
        while (bytes < 280)
        {
            var next = Packet(0x1D, 0x40000001, 280 - bytes - 2);
            bytes += PacketBatch.EntryLength(next, packets[^1], first: false);
            packets.Add(next);
        }
        TestAssert.Equal(280, bytes);
        var last = Packet(0xBE, 0x40001000, 226);
        TestAssert.True(PacketBatch.Fits(bytes, last.Length), "280 + 231 = 511");
        packets.Add(last);
        TestAssert.Equal(513, PacketBatch.Encode(packets).Length);
    }

    private static byte[] Packet(byte opcode, uint netId, int payload)
    {
        var packet = new byte[5 + payload];
        packet[0] = opcode;
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(1), netId);
        return packet;
    }

    [Check("network.retail-shape-sends-routes-and-replication-unsequenced")]
    public static void ShapeMatchesRetailChannels()
    {
        if (!RetailNetwork.Enabled) return; // AMBERLINE_RETAIL_NET=0: the previous shape, nothing to check here
        var route = VisionPackets.WaypointList(0x40000020, [new(100, 100), new(200, 200)], 7);
        var shaped = RetailNetwork.Shape(route);
        TestAssert.Equal(LeagueProtocolConstants.LowPriorityChannel, shaped.Channel);
        TestAssert.Equal(LeaguePacketReliability.Unsequenced, shaped.Reliability);
        TestAssert.True(shaped.Plaintext.Span.SequenceEqual(route.Plaintext.Span), "same bytes");

        var gold = CombatPackets.HeroGold(0x40000020, 500f, 3);
        TestAssert.Equal(LeagueProtocolConstants.CombatChannel, gold.Channel);
        var moved = RetailNetwork.Shape(gold);
        TestAssert.Equal(LeagueProtocolConstants.LowPriorityChannel, moved.Channel, "0xCD goes on channel 4, as retail");
        TestAssert.Equal(LeaguePacketReliability.Unsequenced, moved.Reliability);

        var swing = new PlaintextPacket(LeagueProtocolConstants.CombatChannel, [0x1D, 1, 0, 0, 0x40, 2, 0, 0, 0x40], true,
            LeaguePacketReliability.Unreliable);
        var reliableSwing = RetailNetwork.Shape(swing);
        TestAssert.Equal(LeaguePacketReliability.Reliable, reliableSwing.Reliability, "retail sent attacks reliable");
        TestAssert.Equal(LeagueProtocolConstants.CombatChannel, reliableSwing.Channel);

        var other = CombatPackets.HeroNeutralKills(0x40000020, 1, 4);
        TestAssert.Equal(LeaguePacketReliability.Unsequenced, RetailNetwork.Shape(other).Reliability);
    }

    // A grouped 0xCD as retail sent it (replay 00ced157): three units, the MAP registry (bit 3) of each, sync id 0x0113F5.
    private const string RecordedGroup =
        "cd00000000f51301000308520000400f00000000000000000000000080a2430000803f08530000400f00000000000000000000000080a2430000803f08540000400f00000000000000000000000080a2430000803f";

    [Check("network.retail-replication-timer-turns-every-four-steps")]
    public static void ReplicationTimerTurns()
    {
        // Recorded 1.0.0.132 games: 130 ms between two 0xCD of a client (median). Four of our 1/30 s steps, never five.
        var step = System.Diagnostics.Stopwatch.Frequency / 30.0;
        long last = 0;
        var turns = new List<int>();
        for (var index = 1; index <= 40; index++)
        {
            var now = (long)(index * step);
            if (!Amberline.Network.Sessions.MatchRuntimeNetwork.ReplicationTurnDue(last, now)) continue;
            last = now;
            turns.Add(index);
        }
        TestAssert.True(turns.SequenceEqual(Enumerable.Range(1, 10).Select(turn => turn * 4)), string.Join(",", turns));
    }

    [Check("network.retail-replication-group-reencodes-a-recorded-group")]
    public static void RecordedGroupRoundTrips()
    {
        var recorded = Convert.FromHexString(RecordedGroup);
        var group = new ReplicationGroup();
        TestAssert.True(group.TryAdd(recorded), "a recorded group parses");
        TestAssert.Equal(3, group.Count);
        TestAssert.Equal(recorded.Length, group.Bytes);
        TestAssert.Equal(RecordedGroup, Convert.ToHexString(group.Encode(ReplicationGroup.SyncIdOf(recorded))).ToLowerInvariant(),
            "re-encoded byte for byte");
    }

    [Check("network.retail-replication-group-merges-a-units-blocks")]
    public static void GroupMergesBlocksOfOneUnit()
    {
        var group = new ReplicationGroup();
        TestAssert.True(group.TryAdd(CombatPackets.HeroGoldExp(0x40000020, 500f, 100f, 7).Plaintext.Span));
        TestAssert.True(group.TryAdd(CombatPackets.HeroGold(0x40000020, 510f, 8).Plaintext.Span));
        TestAssert.True(group.TryAdd(CombatPackets.HeroGold(0x40000021, 42f, 3).Plaintext.Span));
        TestAssert.Equal(2, group.Count, "one entry per unit");
        TestAssert.Equal(8u, group.HighestSyncId);
        var bytes = group.Encode(100);
        TestAssert.Equal(100u, ReplicationGroup.SyncIdOf(bytes));
        // Read back: the first unit holds the newer gold and the experience of the first block.
        var check = new ReplicationGroup();
        TestAssert.True(check.TryAdd(bytes) && check.Count == 2 && check.Bytes == bytes.Length, "the group parses back");
        var expected = CombatPackets.HeroGoldExp(0x40000020, 510f, 100f, 1).Plaintext.Span[10..].ToArray();
        TestAssert.True(bytes.AsSpan(10, expected.Length).SequenceEqual(expected), "newer gold, kept experience");
        TestAssert.Equal(9u, ReplicationGroup.NextSyncId(8, 3), "above the last one sent");
        TestAssert.Equal(500u, ReplicationGroup.NextSyncId(8, 500), "never below the block's own");
    }

    [Check("network.retail-route-group-reads-as-the-recorded-layout")]
    public static void RouteGroupLayout()
    {
        var bounds = new NavigationBounds(-500, 15000, -500, 15000);
        var first = VisionPackets.RouteEntry(0x40000019, [new(7000, 7000), new(7100, 7050), new(9000, 7050)], bounds)!;
        var second = VisionPackets.RouteEntry(0x4000001A, [new(1000, 1000)], bounds)!;
        TestAssert.True(VisionPackets.RouteEntry(1, Enumerable.Repeat(new Position2(10, 10), 128).ToArray(), bounds) is null,
            "128 points do not fit the 7-bit count");
        var group = VisionPackets.WaypointGroup(1234, [first, second]);
        TestAssert.Equal(VisionPackets.TeleportOpcode, group[0]);
        TestAssert.Equal(1234u, BinaryPrimitives.ReadUInt32LittleEndian(group.AsSpan(5)));
        TestAssert.Equal((short)2, BinaryPrimitives.ReadInt16LittleEndian(group.AsSpan(9)));
        // The recorded reader (analyses/replays-132, 18 309 of 18 319 retail 0x65 parse exactly with it): u32 header, bit 0 teleport,
        // bits 16-22 the point count; the net id; the delta flags ((count - 2) / 4 + 1 bytes); the first point as two shorts; then per
        // coordinate one byte (flag set) or a short.
        var offset = 11;
        var ids = new List<uint>();
        for (var entry = 0; entry < 2; entry++)
        {
            var header = BinaryPrimitives.ReadUInt32LittleEndian(group.AsSpan(offset));
            var count = (int)((header >> 16) & 0x7F);
            ids.Add(BinaryPrimitives.ReadUInt32LittleEndian(group.AsSpan(offset + 4)));
            offset += 8;
            var flags = group.AsSpan(offset, count > 1 ? ((count - 2) >> 2) + 1 : 0).ToArray();
            offset += flags.Length + 4;
            for (var bit = 0; bit < 2 * (count - 1); bit++) offset += (flags[bit >> 3] >> (bit & 7) & 1) != 0 ? 1 : 2;
        }
        TestAssert.Equal(group.Length, offset, "two entries, nothing left over");
        TestAssert.True(ids.SequenceEqual([0x40000019u, 0x4000001Au]));
        TestAssert.True(VisionPackets.TryReadWaypointList(VisionPackets.WaypointList(7, [new(1, 2), new(3, 4)], 9).Plaintext.Span,
            out var netId, out var syncId, out var points) && netId == 7 && syncId == 9 && points.Length == 2 && points[1] == new Position2(3, 4));
    }
}

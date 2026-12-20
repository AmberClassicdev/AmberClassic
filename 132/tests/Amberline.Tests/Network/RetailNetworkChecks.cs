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
        TestAssert.True(ReferenceEquals(gold, RetailNetwork.Shape(gold, firstReplication: true)), "a unit's first block stays reliable");

        var other = CombatPackets.HeroNeutralKills(0x40000020, 1, 4);
        TestAssert.Equal(LeaguePacketReliability.Unsequenced, RetailNetwork.Shape(other).Reliability);
    }

    [Check("network.retail-store-resends-whole-blocks-after-forget-all")]
    public static void ForgetAllValuesResendsEveryField()
    {
        var store = new ClientReplicationStore();
        var first = CombatPackets.HeroGoldExp(0x40000020, 500f, 100f, 1);
        TestAssert.True(!store.HoldsReplicationOf(first.Plaintext.Span), "a unit the client never got a block for");
        TestAssert.True(store.Process(first, 0x40000020) is not null);
        TestAssert.True(store.HoldsReplicationOf(first.Plaintext.Span));
        TestAssert.True(store.Process(CombatPackets.HeroGoldExp(0x40000020, 500f, 100f, 2), 0x40000020) is null, "nothing new");
        store.ForgetAllValues();
        var again = store.Process(CombatPackets.HeroGoldExp(0x40000020, 500f, 100f, 3), 0x40000020);
        TestAssert.True(again is not null && again.Plaintext.Length == first.Plaintext.Length, "every field again after ForgetAllValues");
        TestAssert.True(store.HoldsReplicationOf(first.Plaintext.Span), "the unit stays held (sync ids kept)");
    }
}

using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Tests.Network;

/// <summary>A unit's routes and dashes repeat its last teleport until the client has answered it (<see cref="TeleportFlags"/>).</summary>
public static class TeleportFlagChecks
{
    private static readonly NavigationBounds Bounds = new(-500, 15000, -500, 15000);

    /// <summary>The 0x7B of the 1.0.0.132 client: a zero net id, the sync id, the count, then net id and teleport id for each flagged entry.</summary>
    internal static byte[] Answer(params (uint NetId, byte Id)[] entries)
    {
        var bytes = new byte[10 + entries.Length * 5];
        bytes[0] = TeleportFlags.AcknowledgementOpcode;
        bytes[9] = (byte)entries.Length;
        for (var index = 0; index < entries.Length; index++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(10 + index * 5), entries[index].NetId);
            bytes[14 + index * 5] = entries[index].Id;
        }
        return bytes;
    }

    [Check("network.teleport-id-waits-for-the-clients-answer")]
    public static void TeleportIdWaitsForTheAnswer()
    {
        const uint hero = 0x40000019, other = 0x4000001A;
        var flags = new TeleportFlags();
        flags.NoteSent(VisionPackets.Teleport(hero, new(7000, 7000), 4, Bounds, 10, staging: new(6000, 6000)).Plaintext.Span);
        flags.NoteSent(VisionPackets.Teleport(other, new(7000, 7000), 9, Bounds, 10).Plaintext.Span);
        TestAssert.Equal((byte?)4, flags.Pending(hero), "the final entry's id, not the staging one's");
        flags.Acknowledge(Answer((hero, 3)));
        TestAssert.Equal((byte?)4, flags.Pending(hero), "an answer to an older teleport");
        flags.Acknowledge(Answer((other, 9), (hero, 4)));
        TestAssert.True(flags.Pending(hero) is null && flags.Pending(other) is null, "both answered");

        flags.NoteSent(VisionPackets.Teleport(hero, new(7000, 7000), 5, Bounds, 11).Plaintext.Span);
        flags.Acknowledge(Answer((hero, 5)).AsSpan(0, 12));
        TestAssert.Equal((byte?)5, flags.Pending(hero), "a cut answer is read no further than its end");
        // A group of routes is not a teleport packet of this server, even when its length fits.
        flags.NoteSent(VisionPackets.WaypointGroup(12, [VisionPackets.RouteEntry(other, [new(1000, 1000), new(1500, 1500)], Bounds)!]));
        TestAssert.True(flags.Pending(other) is null, "a plain route notes nothing");
        flags.Forget(hero);
        TestAssert.True(flags.Pending(hero) is null, "forgotten");
    }

    [Check("network.a-flagged-route-and-dash-read-as-the-recorded-layout")]
    public static void FlaggedEntriesLayout()
    {
        const uint hero = 0x40000019;
        Position2[] route = [new(7000, 7000), new(7100, 7050), new(9000, 7050)];
        var plain = VisionPackets.RouteEntry(hero, route, Bounds)!;
        var flagged = VisionPackets.RouteEntry(hero, route, Bounds, 7)!;
        TestAssert.Equal(0x0003_0001u, BinaryPrimitives.ReadUInt32LittleEndian(flagged), "flag and three points");
        TestAssert.Equal((byte)7, flagged[8], "the id after the net id");
        TestAssert.True(flagged.AsSpan(4, 4).SequenceEqual(plain.AsSpan(4, 4)) && flagged.AsSpan(9).SequenceEqual(plain.AsSpan(8)), "the rest is unchanged");

        var flags = new TeleportFlags();
        var dash = VisionPackets.Dash(hero, route[0], route[1], 1200f, Bounds, 5);
        TestAssert.True(ReferenceEquals(dash, flags.Mark(dash)), "no teleport waiting: the dash as it is");
        flags.NoteSent(VisionPackets.Teleport(hero, route[0], 7, Bounds, 4).Plaintext.Span);
        var marked = flags.Mark(dash).Plaintext.ToArray();
        var before = dash.Plaintext.ToArray();
        TestAssert.Equal(before.Length + 1, marked.Length);
        TestAssert.Equal(0x0002_0001u, BinaryPrimitives.ReadUInt32LittleEndian(marked.AsSpan(11)), "flag and two points");
        TestAssert.Equal((byte)7, marked[19], "the id after the net id");
        TestAssert.True(marked.AsSpan(0, 11).SequenceEqual(before.AsSpan(0, 11)) && marked.AsSpan(20).SequenceEqual(before.AsSpan(19)), "the rest is unchanged");
    }
}

using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: the routes that follow a teleport carry its flag and id, as Riot's did (ClientReplicationStore.TeleportFlagSeconds). A plain route
/// in the teleport's own step made the client slide the model to the landing point, through walls (Discord report, 22 December 2026).
/// </summary>
public static class TeleportRouteChecks150
{
    [Check("network.route-after-a-teleport-carries-its-flag")]
    public static void ARouteAfterATeleportCarriesItsFlag()
    {
        using var match = new Match("FiddleSticks", foeChampion: "Orianna");
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Ally.Position = new Position2(3000, 3000);
        match.Foe.Position = new Position2(7900, 7400);
        match.FarFoe.Position = new Position2(12000, 12000);
        match.Refill();
        var seen = Observe(match, Team.Chaos, match.Foe, 9002);
        match.Advance(1.0);
        // He walks when he casts Crowstorm, so he takes the walk up again in the step he lands in.
        var order = ClientGameplayPackets.MoveOrder(match.Hero.NetId, 2, new Position2(7800, 7800), 0);
        TestAssert.True(match.Runtime.Session.DispatchGameplay(1, 1, order.Plaintext.Span, match.Runtime.Dependencies.Gameplay), "he walks");
        match.Advance(0.4);
        TestAssert.True(match.Cast(3, at: new Position2(match.Hero.Position.X + 300, match.Hero.Position.Z)), "Crowstorm");
        match.Advance(2.5);

        var teleport = seen.Packets.Single(entry => entry.Packet.Plaintext.Span[0] == VisionPackets.TeleportOpcode);
        TestAssert.True(seen.Packets.Any(entry => Math.Abs(entry.At - teleport.At) < 1e-6 && IsRoute(match.Hero, entry.Packet)),
            "the walk goes on in the teleport's step");

        // What that client's connection sends for the hero's movement, in the order it was queued.
        var grid = match.Runtime.Navigation;
        var store = new ClientReplicationStore { RouteBounds = new NavigationBounds(grid.MinX, grid.MaxX, grid.MinZ, grid.MaxZ) };
        var groups = new List<(double At, byte? Teleport, int Points)>();
        void Note(double at, IEnumerable<PlaintextPacket> packets)
        {
            foreach (var packet in packets)
                if (packet.Plaintext.Span[0] == VisionPackets.TeleportOpcode) groups.Add(Entry(at, packet.Plaintext.Span, match.Hero.NetId));
        }
        foreach (var step in seen.Packets.GroupBy(entry => entry.At))
        {
            foreach (var (_, packet) in step)
                if (ReferenceEquals(packet, teleport.Packet) || IsRoute(match.Hero, packet)) Note(step.Key, store.Batch(packet));
            Note(step.Key, store.TakeBatch(step.Key));
        }
        var id = teleport.Packet.Plaintext.Span[19];
        TestAssert.True(groups.Where(group => group.At < teleport.At - 1e-6).All(group => group.Teleport is null), "no flag before the teleport");
        var landing = groups.Where(group => Math.Abs(group.At - teleport.At) < 1e-6).ToList();
        TestAssert.Equal(2, landing.Count);
        TestAssert.Equal((id, 1), (landing[0].Teleport, landing[0].Points));
        TestAssert.Equal(id, landing[1].Teleport);
        TestAssert.True(landing[1].Points > 1, "the walk");

        // A route sent later than the flag's time is plain again.
        var late = teleport.At + ClientReplicationStore.TeleportFlagSeconds + 0.1;
        store.TakeBatch(late);
        groups.Clear();
        store.Batch(VisionPackets.WaypointList(match.Hero.NetId, [new Position2(7000, 7000), new Position2(7200, 7000)], 1_000_000));
        Note(late, store.TakeBatch(late));
        TestAssert.True(groups.Single().Teleport is null, "a later route has no flag");
    }

    private static bool IsRoute(Entity unit, PlaintextPacket packet) =>
        packet.Plaintext.Span[0] == VisionPackets.WaypointListOpcode && packet.Plaintext.Span.Length >= 17 &&
        BinaryPrimitives.ReadUInt32LittleEndian(packet.Plaintext.Span[1..]) == unit.NetId;

    // The one entry of a WaypointGroup: header (count << 16 | teleport flag), net id, teleport id when flagged.
    private static (double At, byte? Teleport, int Points) Entry(double at, ReadOnlySpan<byte> bytes, uint netId)
    {
        TestAssert.Equal((short)1, BinaryPrimitives.ReadInt16LittleEndian(bytes[9..]));
        TestAssert.Equal(netId, BinaryPrimitives.ReadUInt32LittleEndian(bytes[15..]));
        var header = BinaryPrimitives.ReadUInt32LittleEndian(bytes[11..]);
        return (at, (header & 1) == 0 ? null : bytes[19], (int)(header >> 16));
    }
}

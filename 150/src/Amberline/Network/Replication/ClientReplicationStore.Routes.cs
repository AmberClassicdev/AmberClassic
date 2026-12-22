using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Network.Replication;

/// <summary>
/// 1.0.0.150: unit routes as Riot's server sent them, several units in one WaypointGroup (150 0x5E) on channel 4, unsequenced.
/// <para>
/// Evidence: the LoLReplay player replays of patch 1.0.0.150 carry no WaypointList (150 0xB6) at all; every route is a WaypointGroup entry
/// (10.5 groups a second, 3.7 units each, ENet command 9 on channel 4). This server builds one WaypointList (132 0xC2, float points) per
/// unit and route, reliable. Routes that pass this store one after the other, with nothing else between them, become one group (the
/// client's HandleWaypoint entry, points on the 2-unit grid as Riot's); any other packet sends the held group first, so no packet is
/// reordered around a route. The group's sync id is the highest of its routes' (the match's sync ids rise with every route). A route this
/// store cannot put in an entry (more than 127 points, off the grid, sync id 0 or 1) goes out as it was built.
/// </para>
/// <para>
/// An entry naming a unit the client does not have yet is not lost: MovementHelper::HandleWaypoint (0x4c0c90) reads its points first,
/// then keeps them for that net id (0x4c0f35) and goes on with the next entry. The sync id is checked per unit (the unit's movement
/// component, vfunc +0x14), so a group whose sync id is lower than the one before is still applied to units it is new for.
/// </para>
/// </summary>
public sealed partial class ClientReplicationStore
{
    /// <summary>
    /// NOT RETAIL (owner's test switch, 20 December 2026; off by default): the WaypointGroups go out reliable on channel 4 instead of
    /// unsequenced. Riot's 150 server sent them unsequenced, so a lost group is never sent again: the client keeps the unit on its old route
    /// until the next one (a lane minion's refresh 2 s later, a hero's next order), then sets it on the new one, which can show as a small
    /// teleport. With AMBERLINE_RELIABLE_ROUTES=1 in the server's environment, ENet sends a lost group again instead. For an A/B test only.
    /// </summary>
    public static bool ReliableRoutes { get; set; } = Environment.GetEnvironmentVariable("AMBERLINE_RELIABLE_ROUTES") == "1";

    /// <summary>The match's navigation bounds (the grid of the group's points); routes are not grouped without them.</summary>
    public NavigationBounds? RouteBounds { get; set; }

    private readonly List<(uint NetId, Position2[] Points)> _routes = new();
    private uint _routeSync;
    private bool _routeEncrypt;

    /// <summary>Routes put in a group, and the groups sent.</summary>
    public long GroupedRoutes { get; private set; }

    public long RouteGroups { get; private set; }

    /// <summary>
    /// The teleports this client has not confirmed: until it does, the unit's routes carry the teleport flag and id.
    /// <para>
    /// Why it matters: a plain route that reaches the client together with the teleport undoes its jump, and the model slides from where it
    /// was, through walls (seen in the 1.0.0.150 client, 22 December 2026; a Discord report on Fiddlesticks' Crowstorm). A unit that walked
    /// when it cast gets both in one step: the teleport, then the walk it takes up again. The same route with the flag does not slide.
    /// </para>
    /// <para>
    /// When it stops: the client answers every WaypointGroup with a WaypointAcc (150 0x74, built at 0x4c0a0e) that lists the net id and
    /// teleport id of each flagged entry, and nothing else in the packet needs them. Riot's 1.0.0.150/1501 player replays fit a flag kept up to
    /// that answer: repeated on the unsequenced groups for a time that differs from game to game (mostly 0.1 to 0.2 s in ac137bec, longer in
    /// 14aa14e8), and sent once in a reliable reveal (0xB7). Reconstruction: the replays do not hold the client's packets, so the link
    /// between the answer and the end of the flag is inferred.
    /// </para>
    /// </summary>
    private readonly Dictionary<uint, byte> _teleports = new();

    // A teleport sent to this client (VisionPackets.Teleport: one flagged one-point entry, or two when it is staged; the last id counts).
    private void NoteTeleport(ReadOnlySpan<byte> bytes)
    {
        const int header = 11, entry = 13;
        if (bytes.Length < header + entry || bytes[0] != VisionPackets.TeleportOpcode || (bytes.Length - header) % entry != 0) return;
        for (var at = header; at < bytes.Length; at += entry)
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(bytes[at..]) != 0x10001) return;
            _teleports[BinaryPrimitives.ReadUInt32LittleEndian(bytes[(at + 4)..])] = bytes[at + 8];
        }
    }

    /// <summary>WaypointAcc (132 0x7B, 150 0x74): [net id u32][sync id u32][count u8], then count times [net id u32][teleport id u8].</summary>
    public const byte WaypointAccOpcode = 0x7B;

    /// <summary>The client's WaypointAcc: the teleports it names are confirmed, and those units' next routes are plain. An older id confirms nothing.</summary>
    public void ConfirmTeleports(ReadOnlySpan<byte> bytes)
    {
        const int header = 10, entry = 5;
        if (bytes.Length < header || bytes[0] != WaypointAccOpcode || bytes.Length < header + bytes[9] * entry) return;
        for (var index = 0; index < bytes[9]; index++)
        {
            var named = bytes[(header + index * entry)..];
            var netId = BinaryPrimitives.ReadUInt32LittleEndian(named);
            if (_teleports.TryGetValue(netId, out var id) && id == named[4]) _teleports.Remove(netId);
        }
    }

    private byte? TeleportOf(uint netId) => _teleports.TryGetValue(netId, out var id) ? id : null;

    private bool HoldRoute(PlaintextPacket packet)
    {
        if (RouteBounds is not { } bounds) return false;
        var bytes = packet.Plaintext.Span;
        if (bytes.Length < 17 || bytes[0] != VisionPackets.WaypointListOpcode ||
            packet.Channel != LeagueProtocolConstants.LowPriorityChannel || (bytes.Length - 9) % 8 != 0) return false;
        var count = (bytes.Length - 9) / 8;
        var sync = BinaryPrimitives.ReadUInt32LittleEndian(bytes[5..]);
        if (count > 0x7F || sync <= 1) return false;
        var points = new Position2[count];
        for (var index = 0; index < count; index++)
        {
            points[index] = new Position2(BinaryPrimitives.ReadSingleLittleEndian(bytes[(9 + 8 * index)..]),
                BinaryPrimitives.ReadSingleLittleEndian(bytes[(13 + 8 * index)..]));
            try { VisionPackets.Compress(points[index], bounds, "route"); }
            catch (ArgumentOutOfRangeException) { return false; }
        }
        var netId = BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]);
        // A later route of the same unit replaces its earlier one.
        _routes.RemoveAll(route => route.NetId == netId);
        if (_routes.Count == 0) _routeEncrypt = packet.Encrypt;
        _routes.Add((netId, points));
        _routeSync = Math.Max(_routeSync, sync);
        GroupedRoutes++;
        return true;
    }

    // The largest WaypointGroup seen in the 1.0.0.150 spectator replays is 732 bytes (players' 502-614). It is the largest seen, not a rule
    // the client is known to follow; a group that would grow past it is sent as several, the routes kept in order.
    private const int RouteGroupBytes = 745;

    private List<PlaintextPacket> DrainRoutes()
    {
        var packets = new List<PlaintextPacket>();
        if (_routes.Count == 0 || RouteBounds is not { } bounds) return packets;
        var routes = _routes.ToArray();
        _routes.Clear();
        var sync = _routeSync;
        _routeSync = 0;
        AddRouteGroups(packets, routes, sync, bounds);
        return packets;
    }

    private void AddRouteGroups(List<PlaintextPacket> packets, ReadOnlySpan<(uint NetId, Position2[] Points)> routes, uint sync,
        NavigationBounds bounds)
    {
        using var writer = ProtocolEncoding.Writer(11 + routes.Length * 12, out var stream);
        writer.Write(VisionPackets.TeleportOpcode); // 132 WaypointGroup (150 0x5E); teleports use the same packet
        writer.Write(0u);
        writer.Write(sync);
        writer.Write((short)routes.Length);
        var references = new List<LeaguePacketEntityReference>(routes.Length);
        foreach (var (netId, points) in routes)
        {
            VisionPackets.WriteWaypointEntry(writer, netId, points, bounds, TeleportOf(netId));
            references.Add(new LeaguePacketEntityReference(LeaguePacketEntityRole.Hero, netId));
        }
        writer.Flush();
        var bytes = ProtocolEncoding.Finish(stream);
        if (routes.Length > 1 && bytes.Length > RouteGroupBytes)
        {
            var half = routes.Length / 2;
            AddRouteGroups(packets, routes[..half], sync, bounds);
            AddRouteGroups(packets, routes[half..], sync, bounds);
            return;
        }
        RouteGroups++;
        packets.Add(ProtocolEncoding.Packet(LeagueProtocolConstants.LowPriorityChannel, bytes, _routeEncrypt,
            ReliableRoutes ? LeaguePacketReliability.Reliable : LeaguePacketReliability.Unsequenced, [.. references]));
    }
}

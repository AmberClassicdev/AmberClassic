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
/// Known risk, Riot's too: an entry naming a unit the client lacks returns without reading its points, so the rest of that group is
/// misread. Every route here was routed to a client that knows its unit, and the group leaves before any other packet.
/// </para>
/// </summary>
public sealed partial class ClientReplicationStore
{
    /// <summary>The match's navigation bounds (the grid of the group's points); routes are not grouped without them.</summary>
    public NavigationBounds? RouteBounds { get; set; }

    private readonly List<(uint NetId, Position2[] Points)> _routes = new();
    private uint _routeSync;
    private bool _routeEncrypt;

    /// <summary>Routes put in a group, and the groups sent.</summary>
    public long GroupedRoutes { get; private set; }

    public long RouteGroups { get; private set; }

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

    private PlaintextPacket? DrainRoutes()
    {
        if (_routes.Count == 0 || RouteBounds is not { } bounds) return null;
        using var writer = ProtocolEncoding.Writer(11 + _routes.Sum(route => 9 + route.Points.Length * 4), out var stream);
        writer.Write(VisionPackets.TeleportOpcode); // 132 WaypointGroup (150 0x5E); teleports use the same packet
        writer.Write(0u);
        writer.Write(_routeSync);
        writer.Write((short)_routes.Count);
        var references = new List<LeaguePacketEntityReference>(_routes.Count);
        foreach (var (netId, points) in _routes)
        {
            VisionPackets.WriteWaypointEntry(writer, netId, points, bounds);
            references.Add(new LeaguePacketEntityReference(LeaguePacketEntityRole.Hero, netId));
        }
        writer.Flush();
        _routes.Clear();
        _routeSync = 0;
        RouteGroups++;
        return ProtocolEncoding.Packet(LeagueProtocolConstants.LowPriorityChannel, ProtocolEncoding.Finish(stream), _routeEncrypt,
            LeaguePacketReliability.Unsequenced, [.. references]);
    }
}

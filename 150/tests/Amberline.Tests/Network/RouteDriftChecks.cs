using Amberline.Core;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;

namespace Amberline.Tests.Network;

/// <summary>RouteDrift: the route of a unit the server walked away from the clients' drawing goes out again from where the unit stands.</summary>
public static class RouteDriftChecks
{
    private static (RouteDrift Drift, Entity Unit, List<IReadOnlyList<Position2>> Sent) Walking()
    {
        var clock = new GameClock();
        clock.SetVirtual(0.0);
        var world = new WorldState(clock);
        var unit = world.Register(new Entity(0x40000001, EntityKind.Hero, UnitType.Hero, Team.Order, new Position2(1000.0, 1000.0))
        {
            Speed = 300.0,
            Waypoints = [new Position2(2000.0, 1000.0)],
        });
        var sent = new List<IReadOnlyList<Position2>>();
        RouteDrift? drift = null;
        drift = new RouteDrift(world, (moved, route) =>
        {
            sent.Add(route);
            drift!.Note(VisionPackets.WaypointList(moved.NetId, route, 2));
        }) { Enabled = true };
        drift.Note(VisionPackets.WaypointList(unit.NetId, [unit.Position, new Position2(2000.0, 1000.0)], 1));
        return (drift, unit, sent);
    }

    [Check("network.route-drift-leaves-a-unit-on-its-drawing-alone")]
    public static void LeavesAUnitOnItsDrawingAlone()
    {
        var (drift, unit, sent) = Walking();
        for (var step = 0; step < 30; step++)
        {
            unit.Position = new Position2(unit.Position.X + 10.0, unit.Position.Z);
            drift.Step(1.0 / 30.0);
        }
        TestAssert.Equal(0, sent.Count, "a unit walking its route at its speed is not sent again");
    }

    [Check("network.route-drift-resends-a-held-unit-as-a-stop-and-a-pushed-one-from-its-spot")]
    public static void ResendsAHeldUnitAndAPushedOne()
    {
        var (drift, unit, sent) = Walking();
        // The server holds the unit (an attack, a collision) and drops its waypoints; the clients keep walking it.
        unit.Waypoints = [];
        for (var step = 0; step < 6 && sent.Count == 0; step++) drift.Step(1.0 / 30.0);
        TestAssert.Equal(1, sent.Count, "the unit is re-sent once the clients have walked it 40 units past the server's spot");
        TestAssert.Equal(1, sent[0].Count, "a unit the server holds gets a stop");
        TestAssert.Equal(new Position2(1000.0, 1000.0), sent[0][0], "the stop is where the server has it");

        // Collision pushes it 60 units aside while it walks again: the route goes out from where it stands.
        unit.Waypoints = [new Position2(2000.0, 1000.0)];
        drift.Note(VisionPackets.WaypointList(unit.NetId, [unit.Position, new Position2(2000.0, 1000.0)], 3));
        sent.Clear();
        for (var step = 0; step < 4; step++)
        {
            unit.Position = new Position2(unit.Position.X + 10.0, unit.Position.Z);
            drift.Step(1.0 / 30.0);
        }
        TestAssert.Equal(0, sent.Count, "walking again on its new route, it is left alone");
        unit.Position = new Position2(unit.Position.X, unit.Position.Z + 60.0);
        drift.Step(1.0 / 30.0);
        TestAssert.Equal(1, sent.Count, "a pushed unit is re-sent");
        TestAssert.Equal(2, sent[0].Count, "with the rest of its route");
        TestAssert.Equal(unit.Position, sent[0][0], "from where the server has it");
    }
}

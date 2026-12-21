using Amberline.Core;
using Amberline.Data;

namespace Amberline.Tests;

/// <summary>
/// The new Twisted Treeline (map 10): no lane wave spawns inside its own nexus's pathfinding circle (<c>MapLayout.TwistedTreeline2012</c>).
/// Map10's Order barracks markers stand inside HQ_T1's 352.78-unit circle; on the owner's VPS games of 20 December 2026 the Order waves piled
/// on those blocked cells from minute 13-16 and the match fell 19 s behind.
/// </summary>
public static class Map10SpawnChecks
{
    [Check("map10.lane-spawns-stand-outside-their-nexus-stamp")]
    public static void LaneSpawnsOutsideNexusStamp()
    {
        var layout = MapLayout.For(GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012));
        TestAssert.Equal(2, layout.Lanes.Count, "map 10 has the L and R lanes");
        foreach (var lane in layout.Lanes)
        {
            var spine = layout.LanePaths[lane];
            foreach (var (team, spawn) in new[] { (Team.Order, spine[0]), (Team.Chaos, spine[^1]) })
            {
                var nexus = layout.Nexuses.Single(candidate => candidate.Team == team);
                var dx = spawn.X - nexus.Position.X;
                var dz = spawn.Z - nexus.Position.Z;
                var distance = Math.Sqrt(dx * dx + dz * dz);
                TestAssert.True(distance >= nexus.PathfindingRadius + MapLayout.SpawnStampClearance - 1e-6,
                    $"{team} {lane} spawn {distance:F1} units from {nexus.Name}, inside its {nexus.PathfindingRadius:F2} circle and clearance");
                // The first leg still heads into the lane: the next spine point is farther from the nexus than the spawn.
                var next = team == Team.Order ? spine[1] : spine[^2];
                var nx = next.X - nexus.Position.X;
                var nz = next.Z - nexus.Position.Z;
                TestAssert.True(Math.Sqrt(nx * nx + nz * nz) > distance, $"{team} {lane}: the route's next point lies beyond the spawn");
            }
        }
        // The Order markers moved (217 and 292 units from HQ_T1 in the files); the Chaos ones (247 and 309 from HQ_T2) stay.
        var order = layout.Nexuses.Single(candidate => candidate.Team == Team.Order);
        foreach (var lane in layout.Lanes)
        {
            var spawn = layout.LanePaths[lane][0];
            var dx = spawn.X - order.Position.X;
            var dz = spawn.Z - order.Position.Z;
            TestAssert.Near(order.PathfindingRadius + MapLayout.SpawnStampClearance, Math.Sqrt(dx * dx + dz * dz), 1e-3,
                $"Order {lane} spawn on the clearance circle");
        }
    }

    /// <summary>
    /// Map 10's objects stand at their .sco CentralPoint, not at the .SCB pivot (a corner of the mesh). Riot's own packets in the 1.0.0.151
    /// Twisted Treeline replay 0b45a6be carry the .sco values: the respawn point of each team (0xB7), turrets T1_L_02 and T2_L_02 (0x1A).
    /// With the .SCB pivot the Order nexus stamp stood 294 units west of the nexus mesh and the east half of the nexus was walkable.
    /// </summary>
    [Check("map10.objects-stand-at-their-sco-point")]
    public static void ObjectsStandAtScoPoint()
    {
        var layout = MapLayout.For(GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012));
        TestAssert.Near(1059.6169, layout.TeamSpawn(Team.Order).X, 1e-3, "Order respawn x (replay 0b45a6be, 0xB7 at 780 s)");
        TestAssert.Near(7297.6587, layout.TeamSpawn(Team.Order).Z, 1e-3, "Order respawn z");
        TestAssert.Near(14321.0859, layout.TeamSpawn(Team.Chaos).X, 1e-3, "Chaos respawn x");
        TestAssert.Near(7235.3521, layout.TeamSpawn(Team.Chaos).Z, 1e-3, "Chaos respawn z");
        var order = layout.Nexuses.Single(candidate => candidate.Team == Team.Order);
        TestAssert.Near(2981.0388, order.Position.X, 1e-3, "HQ_T1 .sco x");
        TestAssert.Near(7283.0103, order.Position.Z, 1e-3, "HQ_T1 .sco z");
        var chaos = layout.Nexuses.Single(candidate => candidate.Team == Team.Chaos);
        TestAssert.Near(12379.5439, chaos.Position.X, 1e-3, "HQ_T2 .sco x");
        TestAssert.Near(7289.9409, chaos.Position.Z, 1e-3, "HQ_T2 .sco z");
    }

    /// <summary>Nobody walks onto a nexus: every point inside its pathfinding circle (one cell short of the edge) is blocked for movement.</summary>
    [Check("map10.nexus-circle-is-blocked-for-movement")]
    public static void NexusCircleBlocked()
    {
        var paths = GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012);
        GameData.ConfigureDefault(paths);
        try
        {
            var grid = NavigationGrid.Load(paths);
            foreach (var nexus in MapLayout.For(paths).Nexuses)
                for (var dx = -nexus.PathfindingRadius; dx <= nexus.PathfindingRadius; dx += 10)
                    for (var dz = -nexus.PathfindingRadius; dz <= nexus.PathfindingRadius; dz += 10)
                    {
                        if (Math.Sqrt(dx * dx + dz * dz) > nexus.PathfindingRadius - grid.CellSize) continue;
                        var point = new Position2(nexus.Position.X + dx, nexus.Position.Z + dz);
                        TestAssert.True(!grid.IsMovementWalkable(point), $"{nexus.Name} circle is walkable at ({point.X:F0}, {point.Z:F0})");
                    }
        }
        finally { GameData.ConfigureDefault(GameDataPaths.Default); }
    }
}

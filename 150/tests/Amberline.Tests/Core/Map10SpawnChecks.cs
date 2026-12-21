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
}

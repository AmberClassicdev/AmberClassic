using Amberline.Core;

namespace Amberline.Simulation.Movement;

public sealed partial class MovementSystem
{
    // Heroes whose client may still walk a bend the server refused: their route is published once the client's routine stops bending it.
    private readonly HashSet<uint> _bendRefused = new();

    /// <summary>
    /// The client's bend (0x8F1480 in the 1.0.0.150 EXE) moves the points a unit still has to walk sideways, off the units that stand on them,
    /// and reads no cell: beside a building it put a point inside the building's circle, and the unit walked through (a champion clicked round
    /// the Twisted Treeline's Chaos nexus past a wave went 116 units into it). A moved point stays only when it is on floor and its legs cross
    /// nothing the unmoved point's legs did not; otherwise the point goes back where the planner put it, and the client's avoidance step, which
    /// does read the cells, passes the unit. NOT RETAIL: Riot's server code is not in the files we hold.
    /// </summary>
    /// <param name="before">The path the update started from (x, height, z per point).</param>
    /// <param name="bent">The path it returned; refused points are put back here.</param>
    /// <param name="index">The point the unit walks to.</param>
    /// <param name="from">Where the unit stands.</param>
    /// <returns>Whether any point was put back, and whether any bend is left.</returns>
    internal (bool Refused, bool Bent) KeepBendOnFloor(float[]? before, float[] bent, int index, Position2 from)
    {
        if (before is null || before.Length != bent.Length) return (false, true);
        static Position2 At(float[] path, int k) => new(path[k * 3], path[k * 3 + 2]);
        bool Clear(Position2 a, Position2 b) => _navigation.HasHeroMovementLineOfSightLeaving(a, b);
        bool refused = false, left = false;
        var count = bent.Length / 3;
        for (var k = Math.Max(0, index); k < count; k++)
        {
            Position2 planned = At(before, k), moved = At(bent, k);
            if (moved == planned) continue;
            var previous = k == index ? from : At(bent, k - 1);
            var blocked = !_navigation.IsMovementWalkable(moved) && _navigation.IsMovementWalkable(planned) ||
                          !Clear(previous, moved) && Clear(previous, planned) ||
                          k + 1 < count && !Clear(moved, At(before, k + 1)) && Clear(planned, At(before, k + 1));
            if (!blocked)
            {
                left = true;
                continue;
            }
            Array.Copy(before, k * 3, bent, k * 3, 3);
            refused = true;
        }
        return (refused, left);
    }
}

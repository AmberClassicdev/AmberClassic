using Amberline.Core;

namespace Amberline.Simulation.Movement;

public sealed partial class MovementSystem
{
    /// <summary>
    /// Whether a dash of <paramref name="unit"/> can end on <paramref name="point"/> itself: movement floor, outside every static body (a turret,
    /// an inhibitor, a nexus), on the lattice point the client keeps. It is the floor test of <see cref="FurthestWalkableLanding"/> without its
    /// search back towards the dasher.
    /// </summary>
    internal bool IsLandingFloor(Position2 point, Entity unit)
    {
        var landing = ClientWaypoints([point])[0];
        return _navigation.IsMovementWalkable(landing) &&
               StaticBodyObstacles(unit).All(body => DistanceSquared(landing, body.Center) >= body.Radius * body.Radius);
    }
}

using Amberline.Core;

namespace Amberline.Network.Replication;

/// <summary>
/// NOT RETAIL (server time, 22 December 2026). A match's sight tests with the grid's own answers, for the simulation's thread only. Two things are
/// spared: the brush a unit stands in is worked out once for a place (the grid does not change), and a viewer farther from a turret than it can see
/// is turned away on the distance alone, before the brush and height of both ends (<see cref="Data.NavigationGrid.TurretLineOfSightTest"/> answers no
/// for the same reason).
/// </summary>
internal sealed class MatchVisionEnvironment(IVisionEnvironment inner) : IVisionEnvironment
{
    private const int Kept = 4096;
    private readonly Dictionary<(Position2 Point, double Radius), int?> _brush = new();

    public int? BrushIdAt(Position2 point, double selectionRadius)
    {
        if (_brush.TryGetValue((point, selectionRadius), out var brush)) return brush;
        if (_brush.Count >= Kept) _brush.Clear();
        return _brush[(point, selectionRadius)] = inner.BrushIdAt(point, selectionRadius);
    }

    public bool TurretLineOfSightTest(Position2 viewer, double viewerSelectionRadius, double? viewerPerceptionRadius, Position2 turret,
        double turretSelectionRadius, double turretGameplayRadius)
    {
        // The full test compares the distance with the heights in single precision: a unit of margin keeps every viewer it could keep.
        var reach = Math.Min(viewerPerceptionRadius ?? 3000.0, 3000.0) + 1.0;
        var dx = viewer.X - turret.X;
        var dz = viewer.Z - turret.Z;
        return !(dx * dx + dz * dz > reach * reach) &&
            inner.TurretLineOfSightTest(viewer, viewerSelectionRadius, viewerPerceptionRadius, turret, turretSelectionRadius, turretGameplayRadius);
    }

    public double CellSize => inner.CellSize;
    public bool HasGlobalVision(Position2 point) => inner.HasGlobalVision(point);
    public bool HasVisionLos(Position2 source, Position2 target) => inner.HasVisionLos(source, target);
    public bool BrushAllowsVision(Position2 source, Position2 target) => inner.BrushAllowsVision(source, target);
    public int? BrushIdAt(Position2 point) => inner.BrushIdAt(point);

    public bool UnitLineOfSightTest(Position2 viewer, double viewerSelectionRadius, bool viewerInBrush, Position2 target, bool targetInBrush) =>
        inner.UnitLineOfSightTest(viewer, viewerSelectionRadius, viewerInBrush, target, targetInBrush);

    public bool CampMarkerLineOfSightTest(Position2 viewer, double viewerSelectionRadius, double viewerPathfindingRadius, Position2 marker) =>
        inner.CampMarkerLineOfSightTest(viewer, viewerSelectionRadius, viewerPathfindingRadius, marker);
}

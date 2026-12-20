namespace Amberline.Data;

/// <summary>The release line's part of <see cref="NavigationGrid"/> (the 1.0.0.126 line keeps its own copy of this file).</summary>
public sealed partial class NavigationGrid
{
    /// <summary>
    /// Whether a unit's sight walk passes the opaque cells it stands in, within its own SelectionRadius, before it starts blocking
    /// (<see cref="ColumnWalkClear"/>). Recorded 1.0.0.132 games (20 December 2026): retail spawned the wolf 8.1.2 and the small golem 11.1.1 on
    /// their scripted points, which are opaque cells of this grid; from there the walk blocked on its first sample in every direction, so the
    /// two saw nobody and never fought back (batches 219 and 248 moved them instead). Reconstruction: the base unit's sight test is an asserting
    /// stub in the client, so retail's rule for a viewer inside an opaque cell is not known; this one only frees the viewer's own body.
    /// </summary>
    private const bool SightLeavesOwnOpaqueCells = true;
}

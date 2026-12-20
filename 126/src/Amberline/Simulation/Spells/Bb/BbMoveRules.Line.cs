namespace Amberline.Simulation.Spells.Bb;

/// <summary>The release line's rules of the script move natives (the 1.0.0.132 line keeps its own copy of this file).</summary>
internal static class BbMoveRules
{
    /// <summary>
    /// False: <c>BBMoveAway</c> from a unit takes the gap between the two bodies as the distance already covered (W26d, 19 October 2026).
    /// The 1.0.0.132 line measures the centres (its recorded games).
    /// </summary>
    public const bool MoveAwayMeasuresCentres = false;
}

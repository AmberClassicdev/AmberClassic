namespace Amberline.Simulation.Spells.Bb;

/// <summary>The release line's rules of the script move natives (the 1.0.0.126 line keeps its own copy of this file).</summary>
internal static class BbMoveRules
{
    /// <summary>
    /// <c>BBMoveAway</c> from a unit measures the distance already covered between the two centres, not between the two bodies.
    /// Recorded 1.0.0.132 games (264 games): Buster Shot's push (<c>BusterShot</c>: <c>Distance</c> = 5 + the gap
    /// <c>BBDistanceBetweenObjects</c> returns + 600/800/1000) moves its target 600/800/1000 + 5 less the two gameplay radii:
    /// 485, 685 and 885 on a 65-radius target (55 + 65), 670 at rank 2 on an 80-radius one; 71 of the 127 recorded pushes are within 2
    /// units of that, the others end early (terrain, a later move). A gap-to-gap reading gives 605/805/1005. Headbutt's push
    /// (<c>HeadbuttTarget</c>, 700 + the gap) is recorded at about 570 on a 65-radius target, where this rule gives 555 and the
    /// gap-to-gap reading 700; the 15 units are not explained.
    /// </summary>
    public const bool MoveAwayMeasuresCentres = true;
}

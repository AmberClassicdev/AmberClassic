namespace Amberline.Simulation.Movement;

/// <summary>
/// Where a follow dash (<c>BBMoveToUnit</c>) ends on the 1.0.0.150 line: at the followed unit's own point less the script's MoveBackBy.
/// Riot's 1.0.0.150/151 replays: the 0x61 of Nocturne's Paranoia (9), Maokai's Twisted Advance (92) and Lee Sin's Resonating Strike (30+) carries a
/// follow back distance of 0, and the dasher's next waypoint starts 0 to 20 units from a target that stood still (the body shell would be 80+).
/// </summary>
internal static class FollowDashArrival
{
    public const bool EndsInContact = false;
}

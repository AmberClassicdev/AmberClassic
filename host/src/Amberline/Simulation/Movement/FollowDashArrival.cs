namespace Amberline.Simulation.Movement;

/// <summary>
/// Where a follow dash (<c>BBMoveToUnit</c>) ends. This line: at the shell where the two bodies touch (Reconstruction: chasing the centre
/// leaves the caster inside the target). The 1.0.0.150 line has its own copy of this file.
/// </summary>
internal static class FollowDashArrival
{
    public const bool EndsInContact = true;
}

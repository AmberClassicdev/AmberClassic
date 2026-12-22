namespace Amberline.Simulation.Combat;

/// <summary>The release line's part of <see cref="TurretRules"/> (the 1.0.0.132 line keeps its own copy of this file).</summary>
public static partial class TurretRules
{
    /// <summary>
    /// Owner decision (17 December 2026, game 584 ".mark" on the bottom lane): lane turrets reach 800, not the inibins' 750. Ezreal stood
    /// 823 from the Chaos outer turret's centre, inside the circle the client draws and 5 units past the 818 the 750 gave, and the turret
    /// held its fire. The owner first chose 775, then 800 the same evening (a blind spot remained at that turret). The shipped data's 750 is
    /// kept for every other reader. The fountain keeps its 2250.
    /// </summary>
    public const double LaneTurretRange = 800.0;


    /// <summary>Whether a lane turret's reach adds its own radius to the target's (<see cref="CombatService.AttackReach"/>).</summary>
    public const bool ReachAddsTurretRadius = false;

    /// <summary>Whether a lane turret answers a champion's call for help up to its whole attack reach: not on this line.</summary>
    public static bool HelpUsesAttackReach => false;

    /// <summary>Whether a lane turret's reach takes the target's gameplay radius instead of its movement one: not on this line.</summary>
    public static bool ReachUsesGameplayRadius => false;
}

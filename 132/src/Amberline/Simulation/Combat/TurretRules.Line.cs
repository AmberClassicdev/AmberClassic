namespace Amberline.Simulation.Combat;

/// <summary>The release line's part of <see cref="TurretRules"/> (the 1.0.0.126 line keeps its own copy of this file).</summary>
public static partial class TurretRules
{
    /// <summary>
    /// Owner decision (20 December 2026, "Suivre les replays"): lane turrets keep the inibins' 750, and their reach adds the turret's own radius
    /// (<see cref="ReachAddsTurretRadius"/>). Recorded 1.0.0.132 games (every Summoner's Rift replay): the centre-to-centre distance of a target
    /// standing still when shot stops sharply near 900, for minions and champions alike; 750 + 88.4 (the turret's radius) + the target's radius.
    /// The method was checked on caster minions hitting a turret: they stop at 690, 550 + 88.4 + the minion's radius. This replaces the 800 of
    /// 17 December 2026 (game 584: Ezreal at 823 from the turret's centre was not shot; the recorded rule reaches him).
    /// </summary>
    public const double LaneTurretRange = 750.0;

    /// <summary>Whether a lane turret's reach adds its own radius to the target's (<see cref="CombatService.AttackReach"/>).</summary>
    public const bool ReachAddsTurretRadius = true;
}

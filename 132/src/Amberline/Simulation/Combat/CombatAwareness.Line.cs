namespace Amberline.Simulation.Combat;

/// <summary>The release line's part of the lane help in CombatAwareness.cs (<see cref="CombatService"/>) (the 1.0.0.126 line keeps its own copy of this file).</summary>
public sealed partial class CombatService
{
    /// <summary>
    /// Whether a single-target spell's damage to a champion or a minion calls the lane minions for help. Recorded 1.0.0.132 games (20 December 2026,
    /// 60 Summoner's Rift games): when the recording player hit an enemy champion with spells only (no basic attack in the 2 s before), 27 to 47 % of
    /// the enemy minions nearby that were hitting something else turned on the player within 3 s, against 7 % with no hit and 41 % with a basic
    /// attack. Area and persistent spells already called for help; the line now lets single-target spells call too. Probable, not proven: the
    /// games do not say which spells were single-target.
    /// </summary>
    private const bool SingleTargetSpellsCallLaneHelp = true;
}

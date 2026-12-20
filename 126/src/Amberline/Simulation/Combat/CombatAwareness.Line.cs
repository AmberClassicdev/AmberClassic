namespace Amberline.Simulation.Combat;

/// <summary>The release line's part of the lane help in CombatAwareness.cs (<see cref="CombatService"/>) (the 1.0.0.132 line keeps its own copy of this file).</summary>
public sealed partial class CombatService
{
    /// <summary>Whether a single-target spell's damage to a champion or a minion calls the lane minions for help: not on this line.</summary>
    private const bool SingleTargetSpellsCallLaneHelp = false;
}

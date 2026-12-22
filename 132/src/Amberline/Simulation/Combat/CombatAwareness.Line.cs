namespace Amberline.Simulation.Combat;

/// <summary>The release line's part of the lane help in CombatAwareness.cs (<see cref="CombatService"/>) (the 1.0.0.126 line keeps its own copy of this file).</summary>
public sealed partial class CombatService
{
    /// <summary>
    /// Whether a single-target spell's damage to a champion or a minion calls the lane minions for help: no. Recorded 1.0.0.132 games (22 December
    /// 2026, 235 Summoner's Rift games), the share of the hit champion's minions nearby that turned on the aggressor within the next seconds: 14 % after
    /// a targeted spell alone (108 cases), 56 % after a basic attack (210; 50 % for the same players), 26 % after another spell (1 100) and 6 %
    /// with no hit (517). The measurement of 20 December that turned this on (27 to 47 %) mixed targeted spells with area ones. Area and
    /// persistent spells keep calling. The 8 points between a targeted spell and no hit are not explained.
    /// </summary>
    private const bool SingleTargetSpellsCallLaneHelp = false;
}

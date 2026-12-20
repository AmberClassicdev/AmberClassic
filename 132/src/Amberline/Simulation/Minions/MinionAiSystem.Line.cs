namespace Amberline.Simulation.Minions;

/// <summary>The release line's part of <see cref="MinionAiSystem"/> (the 1.0.0.126 line keeps its own copy of this file).</summary>
public sealed partial class MinionAiSystem
{
    /// <summary>
    /// The seconds between two march decisions of a lane minion following its route (<see cref="ResendMarchOrder"/>). Recorded 1.0.0.132 games
    /// (20 December 2026, 39 Summoner's Rift games): the orders of a marching minion fall on its own 0.5 s grid.
    /// </summary>
    private const double LaneMarchDecisionSeconds = 0.5;

    /// <summary>
    /// How near its lane node a marching minion turns to the next one: the median of the recorded games (150 to 475 units left, median 311).
    /// An approximation (owner's choice, 20 December 2026): the exact rule is not in the games.
    /// </summary>
    private const double LaneNodeSwitchDistance = 311.0;

    /// <summary>
    /// On a map with no recorded lane nodes (every map but Summoner's Rift), the seconds between two timed march orders: the earlier value
    /// (2.5 s, the median gap of 60 Summoner's Rift games' early orders), kept where the node rule is not established.
    /// </summary>
    private const double LaneMarchOrderSeconds = 2.5;

    /// <summary>
    /// The share of its attack range at which a ranged minion's chase route ends, from the target's centre (StopPoint); 0 for none.
    /// Recorded 1.0.0.132 games (40 Summoner's Rift games, pathing.md P4): the last route before a minion's first attack on a standing minion
    /// ends, centre to centre, at 465 for a caster (range 550), 256 for a cannon (300) and 150 for a super minion (170): about 0.85 x the range.
    /// A melee minion's (73 for 110) matches the body-edge aim and is left to it. An observation on three types, not a proven rule.
    /// </summary>
    private const double RangedChaseStopFraction = 0.85;

    /// <summary>The attack range above which a minion's chase takes <see cref="RangedChaseStopFraction"/> (lane melee minions reach 110).</summary>
    private const double RangedChaseMinimumRange = 150.0;
}

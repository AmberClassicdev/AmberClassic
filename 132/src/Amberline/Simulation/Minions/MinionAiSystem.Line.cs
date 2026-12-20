namespace Amberline.Simulation.Minions;

/// <summary>The release line's part of <see cref="MinionAiSystem"/> (the 1.0.0.126 line keeps its own copy of this file).</summary>
public sealed partial class MinionAiSystem
{
    /// <summary>
    /// The seconds between two march orders of a lane minion following its route (<see cref="ResendMarchOrder"/>). Recorded 1.0.0.132 games
    /// (20 December 2026, 60 Summoner's Rift games, allied minions in their first 20 s): a marching minion got a new short order every 2.5 s
    /// (median), about 17 a minute, almost always two points: the server's position, then the lane's next __NAV_ node, about 1 100 units on.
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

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
    /// Whether a minion that begins a swing with a route left is stopped at once (<see cref="EngageMove"/>). Recorded 1.0.0.132 games (44
    /// Summoner's Rift games, 22 December 2026, more than 240,000 such swings): about 92 % get a one-point stop, 90 % of them within 35 units of
    /// the place the attack packet gives, so 0 or 1 step of 0.1 s at 325. The other 8 % are not explained.
    /// </summary>
    private const bool StopWalkAtSwing = true;

    /// <summary>
    /// How near its lane node a marching minion must be to turn to the next one, once it is also nearer that node than the one before
    /// (<see cref="LaneNodeAhead"/>). Recorded 1.0.0.132 games (27 Summoner's Rift games, 22 December 2026): 120,389 of 120,404 orders to a new
    /// node meet both conditions, and none comes sooner on a lane leg of any length.
    /// </summary>
    private const double LaneNodeSwitchDistance = 500.0;

    /// <summary>
    /// The way a minion has walked past the point where the two conditions above are met when its order leaves: the shortest one recorded is
    /// 30 units, for both conditions and on every leg (about 0.1 s at 325). Measured as a distance; what retail's server did in it is not known.
    /// </summary>
    private const double LaneNodeSwitchLag = 30.0;

    /// <summary>
    /// On a map with no recorded lane nodes (the Basic Tutorial), the seconds between two timed march orders: the earlier value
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

    /// <summary>
    /// How many of its next lane points a march that a standing body holds, or whose lane head no path reaches, tries to walk to
    /// (<see cref="RepathHeldMarch"/>, <see cref="EngineLaneLead"/>).
    /// </summary>
    private const int HeldMarchPoints = 4;
}

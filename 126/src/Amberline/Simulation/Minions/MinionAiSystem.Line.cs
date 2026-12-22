namespace Amberline.Simulation.Minions;

/// <summary>The release line's part of <see cref="MinionAiSystem"/> (the 1.0.0.132 line keeps its own copy of this file).</summary>
public sealed partial class MinionAiSystem
{
    /// <summary>The seconds between two march decisions of a lane minion following its route: none on this line (the route goes out once).</summary>
    private const double LaneMarchDecisionSeconds = 0.0;

    /// <summary>Not on this line: a swing leaves the route it began on as it is.</summary>
    private const bool StopWalkAtSwing = false;

    /// <summary>Unused on this line (no march orders).</summary>
    private const double LaneNodeSwitchDistance = 0.0;

    /// <summary>Unused on this line (no march orders).</summary>
    private const double LaneNodeSwitchLag = 0.0;

    /// <summary>No timed march orders on this line.</summary>
    private const double LaneMarchOrderSeconds = 0.0;

    /// <summary>
    /// The share of its attack range at which a ranged minion's chase route ends, from the target's centre (StopPoint); 0 for none.
    /// None: every chase aims at the edge of the target's body.
    /// </summary>
    private const double RangedChaseStopFraction = 0.0;

    /// <summary>The attack range above which a minion's chase takes <see cref="RangedChaseStopFraction"/> (lane melee minions reach 110).</summary>
    private const double RangedChaseMinimumRange = 150.0;

    /// <summary>
    /// How many of its next lane points a march that a standing body holds, or whose lane head no path reaches, tries to walk to
    /// (<see cref="RepathHeldMarch"/>, <see cref="EngineLaneLead"/>); 0: this line leaves both as they were.
    /// </summary>
    private const int HeldMarchPoints = 0;
}

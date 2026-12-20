namespace Amberline.Simulation.Minions;

/// <summary>The release line's part of <see cref="MinionAiSystem"/> (the 1.0.0.132 line keeps its own copy of this file).</summary>
public sealed partial class MinionAiSystem
{
    /// <summary>The seconds between two march orders of a lane minion following its route: none on this line (the route goes out once).</summary>
    private const double LaneMarchOrderSeconds = 0.0;

    /// <summary>
    /// The share of its attack range at which a ranged minion's chase route ends, from the target's centre (StopPoint); 0 for none.
    /// None: every chase aims at the edge of the target's body.
    /// </summary>
    private const double RangedChaseStopFraction = 0.0;

    /// <summary>The attack range above which a minion's chase takes <see cref="RangedChaseStopFraction"/> (lane melee minions reach 110).</summary>
    private const double RangedChaseMinimumRange = 150.0;
}

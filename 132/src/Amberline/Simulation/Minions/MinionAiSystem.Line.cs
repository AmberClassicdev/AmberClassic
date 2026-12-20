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
}

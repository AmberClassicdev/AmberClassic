namespace Amberline.Core;

/// <summary>The 1.0.0.132 line's own unit state.</summary>
public sealed partial class Entity
{
    /// <summary>
    /// The <c>Name</c> a script's <c>BBSpawnMinion</c> gave the unit, where <see cref="Name"/> is its character (the call's <c>Skin</c>). It is the name
    /// of the unit's 0x81 SpawnMinion packet. Measured in the 1.0.0.132 replays (264 games): every spawn carries the call's Name and Skin as written
    /// in the shipped script (TestCube / TestCubeRender for Wild Cards, 2 545 spawns; hiu / TestCubeRender10Vision, 15 888; k / TestCubeRender,
    /// 11 626; Portal to the Void / TestCubeRender, 2 686; Jack In The Box / ShacoBox, 2 209). Null for a unit no script named.
    /// </summary>
    public string? SpawnName { get; set; }

    /// <summary>
    /// Whether a Dominion wave unit keeps its lane under a control, as a lane minion does (<see cref="RetainLaneRouteForControl"/>). Without it a
    /// stunned, rooted, feared or pushed unit walked across the map to the enemy base. Recorded 1.0.0.132 games (3 Dominion games, 2,077 units
    /// that are not champions, 18,210 orders): 12 orders end where those units walked to, all from less than 3,000 units away.
    /// </summary>
    private const bool WaveUnitKeepsItsLane = true;
}

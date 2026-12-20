using Amberline.Data;

namespace Amberline.Simulation.Minions;

/// <summary>The release line's part of <see cref="WaveScheduler"/> (the 1.0.0.132 line keeps its own copy of this file).</summary>
public sealed partial class WaveScheduler
{
    /// <summary>A lane minion's health regeneration per second: the table's own value on this line.</summary>
    private static double LineHealthRegen(MinionStatDefinition stats, ChampionData character) => stats.HealthRegen;
}

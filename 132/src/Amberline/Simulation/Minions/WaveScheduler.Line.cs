using Amberline.Data;

namespace Amberline.Simulation.Minions;

/// <summary>The release line's part of <see cref="WaveScheduler"/> (the 1.0.0.126 line keeps its own copy of this file).</summary>
public sealed partial class WaveScheduler
{
    /// <summary>
    /// A lane minion's health regeneration per second: the character's <c>Data*BaseStaticHPRegen</c> plus <c>Data*BaseFactorHPRegen</c> times
    /// its maximum health at the spawn (the LevelScript's health bonus included). Recorded 1.0.0.132 games (20 December 2026, 3 Summoner's Rift
    /// games of 37 to 80 minutes, the 0xCD mHPRegenRate and mMaxHP of every super minion): 14.95 at 3 300 health, 15.25 at 3 500, 18.25 at
    /// 5 500, exactly 10 + 0.0015 x health. Of the lane characters only the two super minions carry a factor (0.0015); the others give 0.
    /// </summary>
    private static double LineHealthRegen(MinionStatDefinition stats, ChampionData character)
    {
        var factor = character.Raw.TryGetValue(InibinReader.KeyHash("Data*BaseFactorHPRegen"), out var value) && value.IsNumeric
            ? value.AsDouble() : 0.0;
        return stats.HealthRegen + factor * stats.MaxHealth;
    }
}

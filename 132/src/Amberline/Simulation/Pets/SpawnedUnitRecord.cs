using Amberline.Core;
using Amberline.Data;

namespace Amberline.Simulation.Pets;

/// <summary>
/// What a unit a script spawns takes from its character record beside its plain stats. Recorded 1.0.0.132 games (136 games, 22 December 2026, the
/// replicated mHPRegenRate and mMaxHP of every <c>BBSpawnMinion</c>, <c>BBSpawnPet</c> and <c>BBCloneUnitPet</c> unit).
/// </summary>
internal static class SpawnedUnitRecord
{
    /// <summary>
    /// Health regeneration: <c>Data*BaseStaticHPRegen</c> plus one <c>Data*HPRegenPerLevel</c> plus <c>Data*BaseFactorHPRegen</c> of the current maximum
    /// health, exactly, for every spawned character (Tibbers 2.3 at 1 200 health, the voidlings, the traps, Olaf's axe, Fizz's shark). Yorick's three
    /// ghouls are the only exception: they replicate 0 where their records give 2 (why is not known).
    /// </summary>
    public static void ApplyHealthRegen(Entity unit, ChampionData record)
    {
        var ghoul = unit.Kind == EntityKind.YorickGhoul;
        unit.HealthRegenPerMaxHealth = 0.0;
        unit.HealthRegen = ghoul ? 0.0 : record.HpRegen + record.HpRegenPerLevel;
        unit.HealthRegenPerMaxHealth = ghoul ? 0.0 : Number(record, "BaseFactorHPRegen", 0.0015);
    }

    // The default is the one the client's character loader gives an absent key (0.0015: read in the running 1.0.0.132 client for the 28 records
    // without it, Teemo's mushroom among them).
    private static double Number(ChampionData record, string key, double absent) =>
        record.Raw.TryGetValue(InibinReader.KeyHash("Data*" + key), out var value) && value.IsNumeric ? value.AsDouble() : absent;
}

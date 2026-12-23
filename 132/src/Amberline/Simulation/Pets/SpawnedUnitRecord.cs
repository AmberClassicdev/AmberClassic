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
    /// health, exactly, for every spawned character (Tibbers 2.3 at 1 200 health, the voidlings, the traps, Olaf's axe, Fizz's shark; 0 for the wards). Yorick's three
    /// ghouls are the only exception: they replicate 0 where their records give 2 (why is not known).
    /// </summary>
    public static void ApplyHealthRegen(Entity unit, ChampionData record)
    {
        var ghoul = unit.Kind == EntityKind.YorickGhoul;
        unit.HealthRegenPerMaxHealth = 0.0;
        unit.HealthRegen = ghoul ? 0.0 : record.HpRegen + record.HpRegenPerLevel;
        unit.HealthRegenPerMaxHealth = ghoul ? 0.0 : Number(record, "BaseFactorHPRegen", 0.0015);
    }

    /// <summary>
    /// The unit's pool, full from <c>Data*BaseMP</c>, and its change per second, <c>Data*BaseStaticMPRegen</c> plus one <c>Data*MPRegenPerLevel</c>: the
    /// recorded games replicate both for every spawned character. A pool that empties is the unit's time bar: a ward's script takes 1 a second
    /// from 180, a Jack in the Box's 0.5 every half second from 60, and the records of Teemo's mushroom (600), Maokai's sapling (25) and Viktor's
    /// storm (25) carry a regeneration of -1, which the engine applies (CombatService.TickSpawnedPools).
    /// </summary>
    public static void ApplyPool(Entity unit, ChampionData record)
    {
        unit.Mana = unit.MaxMana = record.BaseMp;
        unit.ManaRegen = record.MpRegen + record.MpRegenPerLevel;
    }

    // The default is the one the client's character loader gives an absent key (0.0015: read in the running 1.0.0.132 client for the 28 records
    // without it, Teemo's mushroom among them). A present 0 may be stored as a boolean (the wards, Fizz's shark, Wukong and most champions), which
    // the client reads as 0: the recorded wards replicate a rate of 0 and a wounded one stays at 2 or 1 health until its next hit.
    private static double Number(ChampionData record, string key, double absent) =>
        record.Raw.TryGetValue(InibinReader.KeyHash("Data*" + key), out var value) ? value.AsClientFloat() : absent;
}

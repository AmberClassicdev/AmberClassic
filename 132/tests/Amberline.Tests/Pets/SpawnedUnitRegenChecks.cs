using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;
using Amberline.Simulation.Combat;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests.Pets;

/// <summary>
/// The health regeneration of the units scripts spawn, against the values the recorded 1.0.0.132 games replicate (136 games, 22 December 2026): the
/// record's base, one level's gain and <c>Data*BaseFactorHPRegen</c> of the current maximum health, and the health really comes back at that rate.
/// </summary>
public static class SpawnedUnitRegenChecks
{
    [Check("pets.p132-spawned-units-regenerate-as-recorded")]
    public static void SpawnedUnitsRegenerateAtTheRecordedRate()
    {
        // Tibbers (rank 1, 1 200 health): 0.5 + 0.0015 x 1200 = 2.3.
        using (var match = Arena("Annie"))
        {
            TestAssert.True(match.Cast(3, at: new Position2(7000, 7300)), "Tibbers is summoned");
            var tibbers = Spawned(match, "AnnieTibbers");
            TestAssert.Near(0.5 + 0.0015 * tibbers.MaxHealth, tibbers.HealthRegen, 1e-6, "Tibbers' rate");
            Heals(match, tibbers, tibbers.HealthRegen);
        }
        // A mushroom: 0.3 + 0.0015 x 100 = 0.45.
        using (var match = Arena("Teemo"))
        {
            TestAssert.True(match.Cast(3, at: new Position2(7000, 7150)), "a mushroom is planted");
            var mushroom = Spawned(match, "TeemoMushroom");
            TestAssert.Near(0.45, mushroom.HealthRegen, 1e-6, "the mushroom's rate");
            Heals(match, mushroom, 0.45);
        }
    }

    [Check("pets.p132-clones-regenerate-at-the-level-one-rate")]
    public static void ClonesRegenerateAtTheirChampionsLevelOneRate()
    {
        using var match = Arena("Shaco");
        // Regrowth Pendant (1007): +3 health per second in the recorded clones.
        match.Hero.Inventory = [new InventorySlot(1007), null, null, null, null, null];
        match.Runtime.HeroStats.Refresh(match.Hero, push: false);
        TestAssert.True(match.Cast(3), "Hallucinate");
        match.Advance(1.5);
        var clone = match.Runtime.World.Entities.Values.Single(unit => unit.Kind == EntityKind.ShacoClone && unit.Alive);
        var record = GameData.Default.Champion("Shaco");
        var item = new ItemCatalog(GameData.Default.Paths).Get(1007)!.Modifier("FlatHPRegenMod");
        TestAssert.Near(3.0, item, 1e-6, "Regrowth Pendant");
        TestAssert.Near(record.HpRegen + record.HpRegenPerLevel + item, clone.HealthRegen, 1e-6,
            "the record's base, one level's gain and the items, whatever the champion's level");
        Heals(match, clone, clone.HealthRegen);
    }

    /// <summary>The rate each spawned character replicates at the maximum health it was recorded with; a factor stored as a boolean 0 is 0.</summary>
    [Check("pets.p132-spawned-unit-rates-are-the-recorded-ones")]
    public static void TheRecordsGiveTheRecordedRates()
    {
        foreach (var (name, health, rate) in new[]
                 {
                     ("SightWard", 3.0, 0.0), ("VisionWard", 3.0, 0.0), ("WriggleLantern", 3.0, 0.0), ("JarvanIVStandard", 3.0, 0.0),
                     ("ShacoBox", 150.0, 0.0), ("TeemoMushroom", 100.0, 0.45), ("CaitlynTrap", 100.0, 0.65), ("JarvanIVWall", 150.0, 0.725),
                     ("OlafAxe", 540.0, 1.31), ("MalzaharVoidling", 200.0, 0.8), ("AnnieTibbers", 1200.0, 2.3), ("SwainBeam", 385.0, 1.48),
                     ("FizzShark", 445.0, 1.54), ("MonkeyKingFlying", 435.0, 1.15), ("MonkeyKing", 1695.0, 1.15), ("Leblanc", 1440.0, 1.01),
                     ("Shaco", 1197.0, 1.6),
                 })
        {
            var unit = new Entity(1, EntityKind.Pet, UnitType.Monster, Team.Order, default) { MaxHealth = health };
            Simulation.Pets.SpawnedUnitRecord.ApplyHealthRegen(unit, GameData.Default.Champion(name));
            TestAssert.Near(rate, unit.HealthRegen, 1e-4, name);
        }
    }

    /// <summary>A ward takes three hits whenever they come: in the recorded games a wounded one is still at 2 or 1 health minutes later.</summary>
    [Check("pets.p132-wounded-ward-does-not-heal")]
    public static void AWoundedWardDoesNotHeal()
    {
        using var match = Arena("Morgana");
        match.Hero.Inventory = [new InventorySlot(2044), null, null, null, null, null];
        TestAssert.True(SpawnedUnitPoolChecks.UseItem(match, 1, new Position2(7200, 7000)), "the ward is placed");
        var ward = Spawned(match, "SightWard");
        match.Advance(1.0);
        ward.Health = 2.0;
        match.Advance(60.0);
        TestAssert.Equal(2.0, ward.Health, "a minute later");
    }

    internal static Match Arena(string champion)
    {
        var match = new Match(champion);
        // The level-up path, so the character script's own hook gives Teemo his mushroom charges.
        match.Runtime.Combat.AwardHeroProgress(match.Hero, experience: ProgressionRules.ExperienceThreshold(6) - match.Hero.Experience);
        TestAssert.Equal(6, match.Hero.Level, "level six");
        for (var slot = 0; slot < 4; slot++)
        {
            match.Hero.SpellRanks[slot] = 0;
            TestAssert.True(match.Runtime.Spells.RankUp(match.Hero, slot), $"slot {slot} is trained");
        }
        match.Hero.Position = new Position2(7000, 7000);
        match.Ally.Position = new Position2(3000, 3000);
        match.Foe.Position = new Position2(12000, 12000);
        match.Refill();
        return match;
    }

    internal static Entity Spawned(Match match, string name)
    {
        for (var step = 0; step < 60; step++)
        {
            if (match.Runtime.World.Entities.Values.FirstOrDefault(unit => unit.Name == name && unit.Alive) is { } unit) return unit;
            match.Advance(0.1);
        }
        throw new InvalidOperationException($"no {name} was spawned");
    }

    /// <summary>Wounds the unit and measures what four seconds give back.</summary>
    private static void Heals(Match match, Entity unit, double rate)
    {
        unit.Health = unit.MaxHealth * 0.5;
        var before = unit.Health;
        var from = match.Now;
        match.Advance(4.0);
        TestAssert.Near(rate * (match.Now - from), unit.Health - before, rate * 0.05, $"{unit.Name} regains its rate");
    }
}

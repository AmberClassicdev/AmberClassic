using System;
using System.Linq;
using Amberline.Core;
using Amberline.Network.Sessions;
using Amberline.Simulation;
using Amberline.Core.Buffs;
using Amberline.Simulation.Combat;

namespace Amberline.Tests.Items;

/// <summary>
/// The 1.0.0.132 item scripts that still run on 1.0.0.150, at the figures of the V1.0.0.150 patch notes (150/scripts/Patches/3022, 3044, 3078,
/// DeathfireGrasp, and the written Spells/ItemSlow with its 25% row). Each case is driven through the production graph.
/// </summary>
public static class Line150ItemChangeChecks
{
    private static (ItemAcceptanceFollowupChecks.ProductionFixture Fixture, Entity Holder, Entity Other) Duel(string champion, int item)
    {
        var fixture = ItemAcceptanceFollowupChecks.StartProduction(
        [
            new SessionParticipantDefinition(1, 0, "Holder", champion, Team.Order),
            new SessionParticipantDefinition(2, 1, "Other", "Orianna", Team.Chaos),
        ], random: new FixedRandomSource(0.0));
        var holder = fixture.Hero(0);
        var other = fixture.Hero(1);
        holder.HeroAutoAcquire = other.HeroAutoAcquire = false;
        holder.Position = new Position2(7000, 7000);
        other.Position = new Position2(7100, 7000);
        holder.Inventory = [new InventorySlot(item), null, null, null, null, null];
        fixture.Runtime.Tick(0.01);
        other.MaxHealth = other.Health = 100000;
        return (fixture, holder, other);
    }

    private static void Slow(string champion, int item, string row, double amount, double seconds)
    {
        var (fixture, holder, victim) = Duel(champion, item);
        using var production = fixture.Runtime;
        // The 25% roll of Phage and Trinity Force is a BuildingBlocks roll on the match's Lua stream: the next draw is 0.1.
        LuaRollSeam.Next(production.World.LuaRandom, 0.1);
        TestAssert.True(production.Combat.ApplyHit(holder.NetId, victim.NetId, 10, DamageType.Physical, DamageSourceKind.Basic), "the hit lands");
        var rows = victim.Buffs.Where(buff => buff.Name.StartsWith("Internal_") && buff.Name.EndsWith("Slow")).Select(buff => buff.Name).ToArray();
        TestAssert.Equal(row, string.Join(",", rows), $"{item} on {champion} adds {row}");
        var marker = victim.Buffs.Single(buff => buff.Name == "ItemSlow");
        TestAssert.Near(amount, marker.Payload.MoveSpeedMult, 1e-9, $"{item} on {champion} slows by {amount}");
        TestAssert.Near(seconds, marker.ExpiresAt, 0.1, $"{item} on {champion}: the marker lasts {seconds} s");
        TestAssert.Near(seconds, victim.Buffs.Single(buff => buff.Name == row).ExpiresAt, 0.1, $"{item} on {champion}: the row lasts {seconds} s");
    }

    [Check("items.line150.phage-two-seconds-and-twenty-percent-at-range")]
    public static void Phage()
    {
        Slow("Garen", 3044, "Internal_30Slow", -0.30, 2.0);
        Slow("Annie", 3044, "Internal_20Slow", -0.20, 2.0);
    }

    [Check("items.line150.trinity-force-twenty-five-percent-at-range")]
    public static void TrinityForce()
    {
        Slow("Garen", 3078, "Internal_35Slow", -0.35, 2.5);
        Slow("Annie", 3078, "Internal_25Slow", -0.25, 2.5);
    }

    [Check("items.line150.frozen-mallet-two-and-a-half-seconds")]
    public static void FrozenMallet()
    {
        Slow("Garen", 3022, "Internal_40Slow", -0.40, 2.5);
        Slow("Annie", 3022, "Internal_30Slow", -0.30, 2.5);
    }

    [Check("items.line150.deathfire-grasp-gives-no-cooldown-reduction")]
    public static void DeathfireGraspGivesNoCooldownReduction()
    {
        var (fixture, holder, _) = Duel("Annie", 3128);
        using var production = fixture.Runtime;
        TestAssert.True(holder.Buffs.Any(buff => buff.Name == "DeathfireGrasp"), "the item keeps its window buff");
        production.HeroStats.Refresh(holder);
        TestAssert.Near(0.0, holder.CooldownMod, 1e-9, "Deathfire Grasp gives no cooldown reduction in 1.0.0.150");
    }

    [Check("items.line150.abyssal-scepter-aura-ends-at-600")]
    public static void AbyssalScepterAura()
    {
        var (fixture, holder, other) = Duel("Annie", 3001);
        using var production = fixture.Runtime;
        bool Aura() => other.Buffs.Any(buff => buff.Name == "AbyssalScepterAura");
        other.Position = new Position2(7550, 7000);
        production.Tick(1.5);
        TestAssert.True(Aura(), "an enemy at 550 is in the aura");
        other.Position = new Position2(7800, 7000);
        production.Tick(1.0);
        TestAssert.False(Aura(), "an enemy at 800 has left it");
    }

    [Check("items.line150.item-tooltips-show-the-bonus")]
    public static void ItemTooltips()
    {
        void Shows(string champion, int item, int index, Func<Entity, double> expected)
        {
            var (fixture, holder, _) = Duel(champion, item);
            using var production = fixture.Runtime;
            production.Tick(1.0);
            production.Tick(1.0);
            TestAssert.True(holder.ScriptSpellTooltips.TryGetValue(4, out var values), $"{item}: the item's slot has tooltip values");
            TestAssert.True(expected(holder) > 0, $"{item}: the expected value is a real one");
            TestAssert.Near(expected(holder), values![index - 1], 1e-2, $"{item}: @f{index}@");
        }

        Shows("Annie", 3003, 2, hero => 0.03 * hero.MaxMana);
        Shows("Annie", 3004, 2, hero => 0.02 * hero.MaxMana);
        Shows("Garen", 3005, 2, hero => 0.015 * hero.MaxHealth);
        Shows("Garen", 3109, 2, hero => 0.0175 * hero.MaxHealth);
        Shows("Annie", 3128, 2, hero => 15 + 0.05 * hero.AbilityPower);
        Shows("Garen", 3143, 2, hero => 1 + 0.005 * (hero.Armor + hero.SpellBlock));
        Shows("Ashe", 3153, 1, hero => 0.5 * hero.AttackDamage);
    }

    [Check("items.line150.guardian-angel-cooldown-shows-on-the-item")]
    public static void GuardianAngelCooldown()
    {
        var (fixture, holder, other) = Duel("Annie", 3026);
        using var production = fixture.Runtime;
        holder.Inventory = [null, null, new InventorySlot(3026), null, null, null];
        production.Tick(0.5);
        TestAssert.True(production.Combat.ApplyHit(other.NetId, holder.NetId, 100000, DamageType.True), "the lethal hit lands");
        TestAssert.True(holder.Buffs.Any(buff => buff.Name == "GuardianAngel"), "the revival starts");
        TestAssert.Near(0, holder.ItemCooldowns[2], 1e-9, "no cooldown during the revival");
        for (var step = 0; step < 50 && holder.Buffs.Any(buff => buff.Name == "GuardianAngel"); step++) production.Tick(0.1);
        TestAssert.Near(300, holder.ItemCooldowns[2], 0.2, "300 s on the item's slot when the revival ends");
        TestAssert.Equal(BuffType.Internal, holder.Buffs.Single(buff => buff.Name == "HasBeenRevived").Type, "the marker is not a shown buff");
    }

    [Check("items.line150.tear-cooldown-shows-when-the-last-charge-goes")]
    public static void TearCooldown()
    {
        using var match = new BbM3.Match("Annie");
        var hero = match.Hero;
        match.Learn(1);
        hero.Inventory = [null, new InventorySlot(3070), null, null, null, null];
        match.Advance(8);
        void Use()
        {
            match.Refill();
            TestAssert.True(match.Cast(2), "Molten Shield is cast");
        }

        Use();
        TestAssert.Near(0, hero.ItemCooldowns[1], 1e-9, "a charge is left: nothing on the item");
        match.Advance(0.1);
        Use();
        var wait = hero.ItemCooldowns[1];
        TestAssert.True(wait is > 0 and <= 3, $"the last charge goes: the wait for the next is on the item ({wait:0.00})");
        match.Advance(wait - 0.2);
        Use();
        TestAssert.Near(0.2, hero.ItemCooldowns[1], 0.05, "a cast without a charge does not restart it");
        match.Advance(0.6);
        Use();
        TestAssert.True(hero.ItemCooldowns[1] is > 2 and <= 3, "the new charge goes in its turn");
    }

    private sealed class FixedRandomSource(double value) : IRandomSource
    {
        public double NextDouble() => value;
    }
}

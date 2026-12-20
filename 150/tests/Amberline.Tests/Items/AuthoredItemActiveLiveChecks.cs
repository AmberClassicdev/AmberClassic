using Amberline.Core;
using Amberline.Simulation;
using Amberline.Simulation.Combat;

namespace Amberline.Tests;

public static partial class ChampionLiveRegressionChecks
{
    // The actives of the 1.0.0.150 items written for Amberline (150/scripts/Spells/SwordOfFeastAndFamine.lua, IronStylus.lua), through the
    // same item request the shipped actives' live checks use.

    [Check("items.authored150.ruined-king-active")]
    public static void RuinedKingActiveDrainsAndStealsSpeed()
    {
        using var match = new Match("Annie", Team.Order);
        var hero = match.Hero(0);
        var enemy = match.Hero(1);
        hero.Inventory = [new InventorySlot(3153), null, null, null, null, null];
        match.Runtime.Tick(0.01);
        match.Runtime.HeroStats.Refresh(enemy, push: false);
        enemy.Health = enemy.MaxHealth;
        match.Runtime.HeroStats.Refresh(hero, push: false);
        hero.Health = hero.MaxHealth / 4;
        var enemyBefore = enemy.Health;
        var heroBefore = hero.Health;
        var speed = enemy.Speed;
        // 150 + 50 % of the attack damage, physical, through the enemy's armour.
        var damage = (150 + 0.5 * hero.AttackDamage) * CombatRules.ResistanceMultiplier(enemy.Armor);
        match.Cast(0, 4, enemy);
        match.Runtime.Tick(0.01);
        TestAssert.Near(enemyBefore - damage, enemy.Health, 1.0, "the drain's damage");
        TestAssert.True(enemy.Buffs.Any(b => b.Name == "SwordOfFeastAndFamine"), "the enemy is slowed");
        TestAssert.True(hero.Buffs.Any(b => b.Name == "SwordOfFeastAndFamineSelf"), "the holder gains the stolen speed");
        TestAssert.Near(60, hero.ItemCooldowns[0], 0.1, "60 second cooldown");
        TestAssert.True(enemy.Speed < speed * 0.75, $"the enemy keeps 70 % of its speed: {enemy.Speed} of {speed}");
        // The heal rides SwordOfFeastAndFamineTransfuse back from the enemy (Riot's 151 replays: VampHeal.troy when it lands).
        TestAssert.True(hero.Health < heroBefore + 150, $"the heal waits for the missile: {heroBefore} -> {hero.Health}");
        for (var step = 0; step < 300 && hero.Health < heroBefore + 150; step++) match.Runtime.Tick(0.01);
        TestAssert.True(hero.Health >= heroBefore + 150 - 1e-6, $"the holder heals the damage: {heroBefore} -> {hero.Health}");
    }

    [Check("items.authored150.locket-active-shields")]
    public static void LocketActiveShieldsTheHolder()
    {
        using var match = new Match("Annie", Team.Order);
        var hero = match.Hero(0);
        var enemy = match.Hero(1);
        hero.Inventory = [new InventorySlot(3190), null, null, null, null, null];
        match.Runtime.Tick(0.01);
        match.Cast(0, 4, hero);
        match.Runtime.Tick(0.01);
        TestAssert.True(hero.Buffs.Any(b => b.Name == "IronStylusBuff"), "the holder is shielded");
        TestAssert.Near(60, hero.ItemCooldowns[0], 0.1, "60 second cooldown");
        var before = hero.Health;
        TestAssert.True(match.Runtime.Combat.ApplyHit(enemy.NetId, hero.NetId, 100, DamageType.True, DamageSourceKind.Spell), "the hit lands");
        // Level 1: 50 + 10 absorbed of the 100.
        TestAssert.Near(before - 40, hero.Health, 1.0, "the shield takes 60");
        TestAssert.False(hero.Buffs.Any(b => b.Name == "IronStylusBuff"), "a spent shield ends");
        // "Eclipsed" (the 1.0.0.150 tooltip of IronStylusCheck): within 8 seconds a second Locket shield is halved.
        TestAssert.True(hero.Buffs.Any(b => b.Name == "IronStylusCheck"), "the holder is marked for 8 seconds");
        hero.ItemCooldowns[0] = 0;
        match.Cast(0, 4, hero);
        match.Runtime.Tick(0.01);
        before = hero.Health;
        TestAssert.True(match.Runtime.Combat.ApplyHit(enemy.NetId, hero.NetId, 100, DamageType.True, DamageSourceKind.Spell), "the second hit lands");
        TestAssert.Near(before - 70, hero.Health, 1.0, "the second shield takes 30");
    }
}

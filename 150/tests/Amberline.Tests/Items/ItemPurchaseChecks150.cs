using Amberline.Core;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// What an item gives at the purchase and when, measured on Riot's 1.0.0.150/151 replays (replicated stats and gold after each purchase packet).
/// </summary>
public static class ItemPurchaseChecks150
{
    private static Match Open(params int[] items)
    {
        var match = new Match("Garen", foeChampion: "Orianna");
        match.Hero.Level = 18;
        Wear(match);
        match.Advance(0.1);
        match.Runtime.HeroStats.Refresh(match.Hero, push: false);
        if (items.Length > 0) Wear(match, items);
        return match;
    }

    private static void Wear(Match match, params int[] items) =>
        match.Hero.Inventory = [.. Enumerable.Range(0, 6).Select(slot => slot < items.Length ? new InventorySlot(items[slot]) : null)];

    private static void Wait(Match match, double seconds)
    {
        match.Advance(seconds);
        match.Runtime.HeroStats.Refresh(match.Hero, push: false);
    }

    [Check("items150.rageblade-gives-its-record-only")]
    public static void Rageblade()
    {
        using var match = Open();
        var hero = match.Hero;
        var (power, speed, damage) = (hero.AbilityPower, hero.AttackSpeedMod, hero.AttackDamage);
        Wear(match, 3124, 3124);
        Wait(match, 0.1);
        TestAssert.Near(power + 2 * 45.0, hero.AbilityPower, 1e-6, "45 ability power a copy");
        TestAssert.Near(speed, hero.AttackSpeedMod, 1e-6, "no attack speed before the first stack");
        TestAssert.Near(damage + 2 * 35.0, hero.AttackDamage, 1e-6, "35 attack damage a copy");
        Wear(match);
        Wait(match, 0.1);
        TestAssert.Near(power, hero.AbilityPower, 1e-6, "the sale takes back what the copies gave");
        TestAssert.Near(speed, hero.AttackSpeedMod, 1e-6, "and no attack speed");
    }

    [Check("items150.aegis-purchase-shows-no-effect-of-its-own")]
    public static void AegisBuffHooksStayOut()
    {
        using var match = Open(3105);
        Wait(match, 0.5);
        var copy = match.Runtime.Spells.ItemScripts!.LoadoutOf(match.Hero)!.Item(0)!;
        TestAssert.False(copy.InstanceVars["Aegis"] is not null, "the item script's OnBuffActivate did not run");
    }

    [Check("items150.gold-items-start-two-seconds-after-the-purchase")]
    public static void GoldItems()
    {
        foreach (var (item, buff) in new[] { (3093, "AvariceBlade"), (3096, "PhilosophersStone"), (3098, "KagesLuckyPick"), (3132, "HeartOfGold") })
        {
            using var match = Open(item);
            var hero = match.Hero;
            Wait(match, 1.8);
            TestAssert.False(hero.Buffs.Any(row => row.Name == buff), $"{buff}: nothing yet 1.8 s after the purchase");
            Wait(match, 0.6);
            TestAssert.True(hero.Buffs.Any(row => row.Name == buff), $"{buff}: running 2.4 s after the purchase");
            var gaps = 0;
            for (var step = 0; step < 100; step++)
            {
                match.Advance(0.25);
                if (hero.Buffs.Count(row => row.Name == buff) != 1) gaps++;
            }
            TestAssert.Equal(0, gaps, $"{buff}: one window without a gap");
        }
    }

    [Check("items150.athenes-unholy-grail-opens-nine-seconds-after-the-purchase")]
    public static void AthenesUnholyGrail()
    {
        using var match = Open();
        var hero = match.Hero;
        var cooldown = hero.CooldownMod;
        Wear(match, 3174);
        Wait(match, 8.5);
        TestAssert.Near(cooldown, hero.CooldownMod, 1e-6, "no cooldown reduction before nine seconds");
        Wait(match, 1.0);
        TestAssert.Near(cooldown - 0.15, hero.CooldownMod, 1e-6, "15% after nine seconds");
        for (var step = 0; step < 80; step++)
        {
            Wait(match, 0.25);
            TestAssert.Near(cooldown - 0.15, hero.CooldownMod, 1e-6, "and it stays");
        }
    }

    [Check("items150.force-of-nature-is-health-regeneration")]
    public static void ForceOfNature()
    {
        using var match = Open();
        var hero = match.Hero;
        var regen = hero.HealthRegen;
        Wear(match, 3109);
        Wait(match, 0.3);
        TestAssert.Near(regen + 8.0 + 0.0035 * hero.MaxHealth, hero.HealthRegen, 1e-6, "40 per 5 seconds and 0.35% of maximum health a second");
        var alone = hero.HealthRegen;
        Wear(match, 3109, 3065);
        Wait(match, 0.3);
        var health = hero.MaxHealth;
        TestAssert.Near((regen + 8.0 + 0.0035 * health) * 1.15, hero.HealthRegen, 1e-6, "Spirit Visage raises it by 15%");
        TestAssert.True(hero.HealthRegen > alone, "more than without Spirit Visage");
        Wear(match);
        Wait(match, 11.0);
        TestAssert.Near(regen, hero.HealthRegen, 1e-6, "nothing is left once the window has run out");
    }
}

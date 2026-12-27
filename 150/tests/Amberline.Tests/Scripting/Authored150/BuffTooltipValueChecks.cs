using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: buff tooltips with a number (@f1@) that no script of ours filled while Riot's servers send it (0x7D of the 1.0.0.150 and 151 replays).
/// </summary>
public static class Authored150BuffTooltipValueChecks
{
    private static BuffPayload Shown(Entity unit, string buff)
    {
        var state = Buff(unit, buff);
        TestAssert.True(state is not null, $"{buff} is on {unit.Name}: {Names(unit)}");
        return state!.Payload;
    }

    private static void SetLevel(Match match, int level)
    {
        match.Runtime.Combat.AwardHeroProgress(match.Hero, experience: match.Runtime.Combat.ExperienceThreshold(level) - match.Hero.Experience);
        TestAssert.Equal(level, match.Hero.Level, "level");
        match.Advance(10.2);
    }

    [Check("scripting.authored150-malzahar-passive-shows-the-voidling")]
    public static void Malzahar()
    {
        using var match = new Match("Malzahar");
        match.Advance(0.5);
        var shown = Shown(match.Hero, "AlZaharVoidlingDetonation");
        TestAssert.Near(250, shown.TooltipValue1, 1e-6, "health at level 1");
        TestAssert.Near(25, shown.TooltipValue2, 1e-6, "damage at level 1");
        TestAssert.Equal(BuffType.Aura, Buff(match.Hero, "AlZaharVoidlingDetonation")!.Type, "the client is sent the buff");
        SetLevel(match, 6);
        TestAssert.Near(500, shown.TooltipValue1, 1e-6, "health at level 6");
        TestAssert.Near(50, shown.TooltipValue2, 1e-6, "damage at level 6");
    }

    [Check("scripting.authored150-nocturne-passive-shows-its-heal")]
    public static void Nocturne()
    {
        using var match = new Match("Nocturne");
        match.Advance(0.5);
        var shown = Shown(match.Hero, "NocturneUmbraBladesTooltip");
        TestAssert.Near(10, shown.TooltipValue1, 1e-6, "level 1");
        SetLevel(match, 7);
        TestAssert.Near(18, shown.TooltipValue1, 1e-6, "level 7");
        SetLevel(match, 13);
        TestAssert.Near(26, shown.TooltipValue1, 1e-6, "level 13");
    }

    [Check("scripting.authored150-sona-passive-shows-its-damage")]
    public static void Sona()
    {
        using var match = new Match("Sona");
        match.Advance(0.5);
        var shown = Shown(match.Hero, "SonaPassive");
        TestAssert.Near(18, shown.TooltipValue1, 1e-6, "level 1");
        SetLevel(match, 18);
        TestAssert.Near(188, shown.TooltipValue1, 1e-6, "level 18");
    }

    [Check("scripting.authored150-shen-vorpal-blade-shows-its-heal")]
    public static void Shen()
    {
        using var match = new Match("Shen");
        match.Learn(1);
        match.Refill();
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7300, 7000);
        match.Advance(0.2);
        TestAssert.True(match.Cast(0, match.Foe), "Vorpal Blade");
        match.Advance(1.0);
        match.Runtime.Combat.QueueScriptedHit(match.Ally, match.Foe, 1.0, DamageType.True, DamageSourceKind.Spell, 0.0);
        match.Advance(0.2);
        // (6 + 1.5 percent of his maximum health) over three seconds.
        TestAssert.Near((6.0 + 0.015 * match.Hero.MaxHealth) / 3.0, Shown(match.Ally, "ShenVorpalStarHeal").TooltipValue1, 1e-3, "heal per second");
    }

    [Check("scripting.authored150-vladimir-empowered-shows-its-percent")]
    public static void Vladimir()
    {
        for (var rank = 1; rank <= 5; rank++)
        {
            using var match = new Match("Vladimir");
            match.Learn(rank);
            match.Refill();
            match.Advance(0.2);
            var before = match.Hero.HealthRegen;
            TestAssert.True(match.Cast(2, match.Hero), "Tides of Blood");
            match.Advance(0.5);
            TestAssert.Near(3 + rank, Shown(match.Hero, "VladimirTidesofBloodCost").TooltipValue1, 1e-6, $"rank {rank}");
            // The regeneration takes the same percent: the record's, not 132's flat 8.
            TestAssert.Near(1.0 + 0.01 * (3 + rank), match.Hero.HealthRegen / before, 0.002, $"rank {rank}: regeneration");
        }
    }

    /// <summary>The spell tooltips the 132 character scripts still computed with older ratios; Riot's replays (0x7D) and the patch notes give these.</summary>
    [Check("scripting.authored150-spell-tooltips-show-the-ratios-of-150")]
    public static void SpellRatios()
    {
        for (var rank = 1; rank <= 3; rank++)
        {
            using var jax = new Match("Jax");
            Equip(jax, rank);
            var hero = jax.Hero;
            var bonus = hero.ScriptSpellTooltips[0][0];
            TestAssert.True(bonus >= 45 && hero.AbilityPower >= 80, "a B. F. Sword and a Needlessly Large Rod");
            var might = 15 + 10 * rank;
            TestAssert.Near(0.5 * bonus, hero.ScriptSpellTooltips[2][1], 1e-6, $"Counter Strike rank {rank}");
            TestAssert.Near(might + 0.2 * hero.AbilityPower, hero.ScriptSpellTooltips[3][0], 1e-6, $"Grandmaster's Might rank {rank}: magic resist");
            TestAssert.Near(might + 0.3 * bonus, hero.ScriptSpellTooltips[3][1], 1e-6, $"Grandmaster's Might rank {rank}: armor");
            // What the tooltip says is what the spell gives.
            var (armor, resist) = (hero.Armor, hero.SpellBlock);
            TestAssert.True(jax.Cast(3, hero), "Grandmaster's Might");
            jax.Advance(0.6);
            TestAssert.Near(hero.ScriptSpellTooltips[3][1], hero.Armor - armor, 0.01, $"rank {rank}: armor given");
            TestAssert.Near(hero.ScriptSpellTooltips[3][0], hero.SpellBlock - resist, 0.01, $"rank {rank}: magic resist given");
        }
        using var malphite = new Match("Malphite");
        Equip(malphite, 1);
        TestAssert.Near(0.3 * malphite.Hero.Armor, malphite.Hero.ScriptSpellTooltips[2][0], 1e-6, "Ground Slam: armor");
        TestAssert.Near(0.2 * malphite.Hero.AbilityPower, malphite.Hero.ScriptSpellTooltips[2][1], 1e-6, "Ground Slam: ability power");

        static void Equip(Match match, int rank)
        {
            match.Hero.Inventory = [new InventorySlot(1038), new InventorySlot(1058), null, null, null, null];
            match.Learn(rank);
            match.Refill();
            match.Advance(1.2);
        }
    }
}

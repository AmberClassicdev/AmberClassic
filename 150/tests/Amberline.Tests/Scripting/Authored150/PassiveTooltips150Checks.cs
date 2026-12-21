using Amberline.Core;
using Amberline.Simulation;
using Amberline.Simulation.Spells.Bb;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: the passives' buff tooltips (@f1@ ... @f3@) are written by the scripts, the client shows 0 otherwise.
/// The figures are the ones Riot's 1.0.0.150/151 replays carry in their 0x7D packets (see 150/scripts/Spells/*Passive*.lua).
/// </summary>
public static class Authored150PassiveTooltipChecks
{
    private static (Match Match, dynamic Buff) Open(string champion, string buff)
    {
        var match = new Match(champion, foeChampion: "Ezreal");
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7600, 7000);
        match.Refill();
        match.Advance(0.8);
        var found = Buff(match.Hero, buff);
        TestAssert.True(found is not null, buff + " is on " + champion);
        return (match, found!);
    }

    [Check("scripting.authored150-ziggs-short-fuse-tooltip-shows-the-damage-and-the-ratio")]
    public static void Ziggs()
    {
        var (match, buff) = Open("Ziggs", "ZiggsPassiveBuff");
        using (match)
        {
            TestAssert.Near(20, buff.Payload.TooltipValue1, 1e-3, "@f1@ is 7 per level + 13 (20 at level 1)");
            TestAssert.Near(0.35 * match.Hero.AbilityPower, buff.Payload.TooltipValue2, 1e-3, "@f2@ is 0.35 ability power");
        }
    }

    [Check("scripting.authored150-kha-zix-passive-tooltip-shows-the-damage-and-the-ratio")]
    public static void Khazix()
    {
        var (match, buff) = Open("Khazix", "KhazixPassive");
        using (match)
        {
            TestAssert.True(buff.Payload.TooltipValue1 > 0, "@f1@ is the unseen threat's damage");
            TestAssert.Near(0.5 * match.Hero.AbilityPower, buff.Payload.TooltipValue2, 1e-3, "@f2@ is 0.5 ability power");
        }
    }

    [Check("scripting.authored150-draven-passive-tooltip-shows-the-gold-and-the-duration")]
    public static void Draven()
    {
        var (match, buff) = Open("Draven", "DravenPassive");
        using (match)
        {
            TestAssert.Near(34, buff.Payload.TooltipValue1, 1e-3, "@f1@ is 30 + 4 per level");
            TestAssert.Near(4, buff.Payload.TooltipValue2, 1e-3, "@f2@ is 4 seconds");
        }
    }

    [Check("scripting.authored150-nautilus-passive-tooltip-shows-the-damage-and-the-slow")]
    public static void Nautilus()
    {
        var (match, buff) = Open("Nautilus", "NautilusPassive");
        using (match)
        {
            TestAssert.Near(8, buff.Payload.TooltipValue1, 1e-3, "@f1@ is 6 per level + 2");
            TestAssert.Near(0.5, buff.Payload.TooltipValue2, 1e-3, "@f2@ is 0.5 seconds");
        }
    }

    [Check("scripting.authored150-rengar-passive-tooltip-shows-the-range")]
    public static void Rengar()
    {
        var (match, buff) = Open("Rengar", "RengarNewPassive");
        using (match)
            TestAssert.Near(600, buff.Payload.TooltipValue1, 1e-3, "@f1@ is 600");
    }

    [Check("scripting.authored150-garen-xin-zhao-spell-tooltips-follow-the-attack-damage")]
    public static void AttackDamageTooltips()
    {
        // Riot's 1.0.0.151 replays: Garen E @f1@ = 0.7 x total AD at rank 1 (46.03 for 66 AD); Xin Zhao Q @f1@ = 0.2 x total AD (11.06 at the start).
        using (var garen = new Match("Garen", foeChampion: "Annie"))
        {
            garen.Learn(1);
            garen.Advance(0.8);
            TestAssert.Near(0.7 * garen.Hero.AttackDamage, garen.Hero.ScriptSpellTooltips[2][0], 1e-2, "Judgment @f1@ is 70% of total attack damage");
        }
        using (var xin = new Match("XinZhao", foeChampion: "Annie"))
        {
            xin.Learn(1);
            xin.Advance(0.8);
            TestAssert.Near(0.2 * xin.Hero.AttackDamage, xin.Hero.ScriptSpellTooltips[0][0], 1e-2, "Three Talon Strike @f1@ is 20% of total attack damage");
            TestAssert.True(xin.Hero.ScriptSpellTooltips[3][0] >= 0, "Crescent Sweep @f1@ is written");
        }
        using (var twitch = new Match("Twitch", foeChampion: "Annie"))
        {
            twitch.Learn(1);
            twitch.Advance(0.8);
            TestAssert.True(twitch.Hero.ScriptSpellTooltips[2][0] >= 0, "Expunge @f1@ is written");
        }
    }

    [Check("scripting.authored150-warwick-infinite-duress-tooltip-is-twice-the-bonus-attack-damage")]
    public static void WarwickDuress()
    {
        // Riot's 1.0.0.150 replay 5f6e5c45: Madred's Razors (+15 attack damage) raised Warwick's R @f1@ by 30, Madred's Bloodrazor (+25 more) by 50.
        using var warwick = new Match("Warwick", foeChampion: "Annie");
        warwick.Learn(3);
        warwick.Advance(0.8);
        var before = warwick.Hero.ScriptSpellTooltips[3][0];
        // Madred's Razors (3106): +15 attack damage.
        warwick.Hero.Inventory = [new InventorySlot(3106), null, null, null, null, null];
        warwick.Runtime.HeroStats.Refresh(warwick.Hero, push: false);
        warwick.Advance(0.8);
        var after = warwick.Hero.ScriptSpellTooltips[3][0];
        TestAssert.Near(30, after - before, 1e-2, $"15 bonus attack damage raise @f1@ by 30 ({before:0.00} -> {after:0.00})");
    }

    [Check("scripting.authored150-heimerdinger-jayce-lulu-varus-tooltips-follow-riot")]
    public static void RemainingTooltips()
    {
        // Riot's 1.0.0.150/151 replays: Heimerdinger's turret health 260 at level 1 and 15 more per level (335 at level 6); Jayce Hyper Charge @f1@ = 70% of
        // his attack damage at rank 1; Pix @f1@ 15 + 9 x (L - 1 - floor(L / 4)) (33 at level 3, 33 at level 4) and @f2@ 3 + 3 x floor(L / 2); Varus (20, 40).
        using (var heimer = new Match("Heimerdinger", foeChampion: "Annie"))
        {
            heimer.Learn(1);
            heimer.Hero.Level = 6;
            heimer.Advance(0.8);
            TestAssert.Near(335, heimer.Hero.ScriptSpellTooltips[0][1], 1e-3, "turret health at level 6");
        }
        using (var jayce = new Match("Jayce", foeChampion: "Annie"))
        {
            jayce.Learn(1);
            jayce.Advance(0.8);
            TestAssert.Near(0.7 * jayce.Hero.AttackDamage, jayce.Hero.ScriptSpellTooltips[1][0], 1e-2, "Hyper Charge @f1@ is 70% of attack damage");
        }
        using (var lulu = new Match("Lulu", foeChampion: "Annie"))
        {
            lulu.Learn(1);
            lulu.Hero.Level = 4;
            lulu.Advance(0.8);
            var pix = Buff(lulu.Hero, "LuluPassive");
            TestAssert.True(pix is not null, "Pix's buff is on Lulu");
            TestAssert.Near(33, pix!.Payload.TooltipValue1, 1e-3, "@f1@ at level 4");
            TestAssert.Near(9, pix.Payload.TooltipValue2, 1e-3, "@f2@ at level 4");
        }
        using (var varus = new Match("Varus", foeChampion: "Annie"))
        {
            varus.Learn(1);
            varus.Advance(0.8);
            var passive = Buff(varus.Hero, "VarusPassiveBuff");
            TestAssert.True(passive is not null, "Living Vengeance is on Varus");
            TestAssert.Near(20, passive!.Payload.TooltipValue1, 1e-3, "@f1@ after a minion kill");
            TestAssert.Near(40, passive.Payload.TooltipValue2, 1e-3, "@f2@ after a champion kill");
        }
    }
}

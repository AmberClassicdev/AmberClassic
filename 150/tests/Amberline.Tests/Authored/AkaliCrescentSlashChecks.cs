using Amberline.Core;
using Amberline.Data;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Akali's Crescent Slash sets off Mark of the Assassin (patch notes 1.0.0.142, 150/scripts/Patches/AkaliShadowSwipe.lua).
/// Expected numbers are read from the player's 150 spell data.
/// </summary>
public static class AkaliCrescentSlashChecks
{
    [Check("authored150.akali-crescent-slash-sets-off-the-mark")]
    public static void CrescentSlashSetsOffTheMark()
    {
        using var match = new Match("Akali", foeChampion: "Orianna");
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7200, 7000);
        match.Foe.SpellBlock = 0.0;
        match.Foe.Armor = 0.0;
        match.Foe.Health = match.Foe.MaxHealth = 5000.0;
        var mark = GameData.Default.Spell("AkaliMota", 3).EffectNumber(1, 1);
        var energyBack = GameData.Default.Spell("AkaliMota", 3).EffectNumber(2, 1);

        TestAssert.True(match.Cast(0, target: match.Foe), "Q accepted");
        match.Advance(1.0);
        TestAssert.True(Buff(match.Foe, "AkaliMota") is not null, "the foe carries the mark");
        var before = HitsOn(match, "Foe").Count;
        match.Hero.Mana = 100.0;
        TestAssert.True(match.Cast(2), "E accepted");
        match.Advance(0.6);
        var hits = HitsOn(match, "Foe").Skip(before).ToList();
        TestAssert.Equal(1, hits.Count(hit => Math.Abs(hit.Raw - mark) < 0.5), $"one mark hit of Effect1 = {R(mark)} (no ability power here)");
        TestAssert.True(Buff(match.Foe, "AkaliMota") is null, "the mark is used up");
        var cost = GameData.Default.Spell("AkaliShadowSwipe", 5).ManaCosts[0];
        // Energy also regenerates during the 0.6 s (10 a second): without the mark's return the bar would sit near 100 - cost + 6.
        TestAssert.Near(100.0 - cost + energyBack + 6.0, match.Hero.Mana, 1.0, $"the slash costs {R(cost)} energy and the mark gives {R(energyBack)} back");
    }
}

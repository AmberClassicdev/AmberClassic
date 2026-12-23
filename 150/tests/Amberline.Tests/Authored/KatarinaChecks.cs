using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Katarina's 1.0.0.150 kit as written in 150/scripts (the 150 client ships no gameplay script for her remade kit). Expected
/// numbers are read from the player's spell data, as the scripts read them.
/// </summary>
public static class KatarinaChecks
{
    private static double Effect(string spell, int effect, int rank) => GameData.Default.Spell(spell, 3).EffectNumber(effect, rank);
    private static double Ratio(string spell, int which = 1) => which == 2 ? GameData.Default.Spell(spell, 5).Coefficient2 : GameData.Default.Spell(spell, 5).Coefficient;

    private static Match Arena(int rank = 1)
    {
        var match = new Match("Katarina", foeChampion: "Orianna");
        match.Learn(rank);
        match.GiveAbilityPower();
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7300, 7000);
        match.Foe.SpellBlock = 0.0;
        return match;
    }

    [Check("authored150.katarina-bouncing-blade-bounces-four-times-ten-percent-less-each-and-marks")]
    public static void BouncingBlade()
    {
        using var match = Arena();
        var units = Enumerable.Range(0, 5).Select(i => Enemy(match, "U" + i, new Position2(7500 + 200 * i, 7000))).ToArray();
        foreach (var unit in units) unit.SpellBlock = 0;
        var first = Effect("KatarinaQ", 2, 1) + Ratio("KatarinaQ") * match.Hero.AbilityPower;
        TestAssert.True(match.Cast(0, match.Foe), "Q casts");
        match.Advance(3.0);
        TestAssert.Near(first, HitsOn(match, "Foe").Single().Dealt, 0.05, "the first hit is Effect2 + Coefficient x AP");
        for (var i = 0; i < 4; i++)
            TestAssert.Near(first * (1 - 0.1 * (i + 1)), HitsOn(match, "U" + i).Single().Dealt, 0.05, $"bounce {i + 1} deals {10 * (i + 1)}% less");
        TestAssert.Equal(0, HitsOn(match, "U4").Count, "a fifth bounce does not happen");
        TestAssert.True(Buff(match.Foe, "KatarinaQMark") is not null && Buff(units[3], "KatarinaQMark") is not null, "every unit hit is marked");
    }

    [Check("authored150.katarina-mark-detonates-on-her-next-hit-once")]
    public static void MarkDetonates()
    {
        using var match = Arena();
        var mark = Effect("KatarinaQ", 3, 1) + Ratio("KatarinaQ", 2) * match.Hero.AbilityPower;
        TestAssert.True(match.Cast(0, match.Foe), "Q casts");
        match.Advance(1.0);
        match.Hero.Position = new Position2(7200, 7000);
        TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), "attack queued");
        match.Advance(1.7);
        TestAssert.Equal(1, HitsOn(match, "Foe").Count(hit => Math.Abs(hit.Dealt - mark) < 0.05), "the attack detonates the mark once");
        TestAssert.True(Buff(match.Foe, "KatarinaQMark") is null, "the mark is gone");
        TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), "second attack queued");
        match.Advance(1.5);
        TestAssert.Equal(1, HitsOn(match, "Foe").Count(hit => Math.Abs(hit.Dealt - mark) < 0.05), "no second detonation");
    }

    [Check("authored150.katarina-sinister-steel-hits-around-her-and-hastes-on-a-champion")]
    public static void SinisterSteel()
    {
        using var match = Arena();
        match.Hero.Position = new Position2(7100, 7000);
        var far = Enemy(match, "Far", new Position2(7600, 7000));
        match.Runtime.HeroStats.Refresh(match.Hero, push: false);
        var speed = match.Hero.Speed;
        TestAssert.True(match.Cast(1, at: match.Hero.Position), "W casts");
        match.Advance(0.3);
        var expected = Effect("KatarinaW", 1, 1) + Ratio("KatarinaW") * match.Hero.AbilityPower;
        TestAssert.Near(expected, HitsOn(match, "Foe").Single().Dealt, 0.05, "Effect1 + Coefficient x AP (no bonus AD)");
        TestAssert.Equal(0, HitsOn(match, "Far").Count, "a unit 500 away is not hit");
        TestAssert.True(Buff(match.Hero, "KatarinaWHaste") is not null, "hitting a champion hastes her");
        match.Runtime.HeroStats.Refresh(match.Hero, push: false);
        TestAssert.True(match.Hero.Speed > speed, "she is faster");
        match.Advance(1.2);
        TestAssert.True(Buff(match.Hero, "KatarinaWHaste") is null, "the haste lasts 1 s");
    }

    [Check("authored150.katarina-shunpo-blinks-hits-and-reduces-damage")]
    public static void Shunpo()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(2, match.Foe), "E casts");
        match.Advance(0.1);
        // Riot's 1.0.0.150 replay: 120 past the centre of a champion of radius 65 (the gap between the bodies plus 250).
        TestAssert.Near(match.Foe.Position.X + 250.0 - match.Hero.CombatRadius - match.Foe.CombatRadius, match.Hero.Position.X, 3.0, "she lands past the target");
        match.Advance(0.9);
        TestAssert.Near(Effect("KatarinaE", 1, 1) + Ratio("KatarinaE") * match.Hero.AbilityPower, HitsOn(match, "Foe").First(hit => hit.Kind == "Spell").Dealt, 0.05,
            "Effect1 + Coefficient x AP");
        TestAssert.True(Buff(match.Hero, "KatarinaEReduction") is not null, "she takes less damage");
        match.Advance(1.5);
        TestAssert.True(Buff(match.Hero, "KatarinaEReduction") is not null, "still on 2.5 s in");
        match.Advance(1.0);
        TestAssert.True(Buff(match.Hero, "KatarinaEReduction") is null, "for 3 s (150 tooltip)");
    }

    [Check("authored150.katarina-death-lotus-throws-ten-volleys-at-the-three-closest-champions")]
    public static void DeathLotus()
    {
        using var match = Arena(1);
        match.FarFoe.Position = new Position2(7000, 7400);
        match.FarFoe.SpellBlock = 0;
        TestAssert.True(match.Cast(3, at: match.Hero.Position), "R casts");
        match.Advance(3.0);
        var dagger = (Effect("KatarinaR", 1, 1) + Ratio("KatarinaR") * match.Hero.AbilityPower) / 10;
        var foe = HitsOn(match, "Foe");
        TestAssert.True(foe.Count is >= 9 and <= 10, $"9 or 10 daggers on the foe ({foe.Count})");
        TestAssert.Near(dagger, foe[0].Dealt, 0.05, "a dagger is a tenth of the whole");
        TestAssert.True(HitsOn(match, "FarFoe").Count >= 9, "the second champion is hit too");
        TestAssert.True(Buff(match.Foe, "GrievousWound") is not null, "daggers wound");
    }
}

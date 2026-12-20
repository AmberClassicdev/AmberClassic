using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;
using Amberline.Simulation.Spells;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Kha'Zix's 1.0.0.150 evolutions as written in 150/scripts: the point from each Void Assault rank, the evolved spells the passive
/// swaps in, and each evolution's effect. Numbers are read from the player's spell data; the W cone's 22 degrees is the script's choice.
/// </summary>
public static class KhazixEvolutionChecks
{
    private static double Effect(string spell, int effect, int rank) => GameData.Default.Spell(spell, 3).EffectNumber(effect, rank);

    private static Match Arena()
    {
        var match = new Match("Khazix", foeChampion: "Orianna");
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7150, 7000);
        match.Foe.Armor = 0.0;
        match.Foe.SpellBlock = 0.0;
        return match;
    }

    /// <summary>A Void Assault rank as the player spends it (the rank, then CharOnLevelUpSpell), then the evolve request on <paramref name="slot"/>.</summary>
    private static void Evolve(Match match, int slot)
    {
        match.Hero.SpellRanks[3] = Math.Max(1, match.Hero.SpellRanks[3]);
        match.Module.OnRankUp(match.Runtime.Spells, match.Hero, 3, match.Hero.SpellRanks[3]);
        TestAssert.True(match.Runtime.Spells.Evolve(match.Hero, slot), $"the point from the R rank evolves slot {slot} ({match.Hero.EvolvePoints} points)");
        match.Advance(0.5);
    }

    [Check("authored150.khazix-evolve-each-r-rank-gives-a-point-and-claws-swap-q-and-add-range")]
    public static void Claws()
    {
        using var match = Arena();
        var range = match.Hero.AttackRange;
        match.Module.OnRankUp(match.Runtime.Spells, match.Hero, 3, 1);
        TestAssert.Equal(1, match.Hero.EvolvePoints, "one point for the first R rank");
        TestAssert.True(match.Cast(0, match.Foe), "Q casts");
        match.Advance(0.5);
        var left = match.Hero.SpellCooldowns[0];
        TestAssert.True(match.Runtime.Spells.Evolve(match.Hero, 0), "Q evolves");
        match.Advance(0.5);
        TestAssert.Equal("KhazixQLong", match.Module.SpellName(match.Hero, 0), "the slot holds KhazixQLong");
        TestAssert.Near(range + Effect("KhazixQ", 5, 1), match.Hero.AttackRange, 1, "attack range + Effect5");
        TestAssert.Near(left - 0.5, match.Hero.SpellCooldowns[0], 0.15, "the cooldown left is kept through the swap");
        TestAssert.Equal(0, match.Hero.EvolvePoints, "the point is spent");
    }

    [Check("authored150.khazix-evolved-q-adds-a-share-of-missing-health-on-isolated-targets")]
    public static void ClawsDamage()
    {
        using var match = Arena();
        Evolve(match, 0);
        match.Foe.Health = match.Foe.MaxHealth - 400;
        TestAssert.True(match.Cast(0, match.Foe), "evolved Q casts");
        match.Advance(1.0);
        var expected = Effect("KhazixQLong", 2, 1) + Effect("KhazixQLong", 3, 1) / 100.0 * 400;
        TestAssert.Near(expected, HitsOn(match, "Foe").Single(hit => hit.Kind.StartsWith("Spell")).Dealt, 0.05, "Effect2 + Effect3% of missing health");
    }

    [Check("authored150.khazix-evolved-w-fires-three-spikes-and-spends-unseen-threat")]
    public static void SpikeRacks()
    {
        using var match = Arena();
        Evolve(match, 1);
        TestAssert.Equal("KhazixWLong", match.Module.SpellName(match.Hero, 1), "the slot holds KhazixWLong");
        match.Foe.Position = new Position2(7600, 7000);
        var angle = 22.0 * Math.PI / 180.0;
        var side = Enemy(match, "Side", new Position2(7000 + 600 * Math.Cos(angle), 7000 + 600 * Math.Sin(angle)));
        var other = Enemy(match, "Other", new Position2(7000 + 600 * Math.Cos(angle), 7000 - 600 * Math.Sin(angle)));
        ScriptBuff(match.Runtime, match.Hero, "KhazixPDamage", 25000);
        TestAssert.True(match.Cast(1, at: new Position2(8000, 7000)), "evolved W casts");
        match.Advance(1.5);
        TestAssert.Equal(1, HitsOn(match, "Foe").Count(hit => hit.Kind.StartsWith("Spell")), "the middle spike strikes once");
        TestAssert.True(HitsOn(match, "Side").Count(hit => hit.Kind.StartsWith("Spell")) == 1 && HitsOn(match, "Other").Count(hit => hit.Kind.StartsWith("Spell")) == 1,
            $"each side spike strikes its unit once ({Names(side)} / {Names(other)})");
        TestAssert.True(Buff(match.Hero, "KhazixPDamage") is null, "Unseen Threat is spent");
        TestAssert.True(Buff(match.Foe, "KhazixPSlow") is not null && Buff(side, "KhazixPSlow") is not null, "every unit struck is slowed");
    }

    [Check("authored150.khazix-evolved-e-leaps-900-and-resets-on-a-champion-kill")]
    public static void Wings()
    {
        using var match = Arena();
        Evolve(match, 2);
        TestAssert.Equal("KhazixELong", match.Module.SpellName(match.Hero, 2), "the slot holds KhazixELong");
        match.Foe.Position = new Position2(9000, 9000);
        TestAssert.True(match.Cast(2, at: new Position2(9000, 7000)), "evolved E casts");
        match.Advance(2.5);
        TestAssert.Near(7900, match.Hero.Position.X, 30, "he lands 900 away");
        TestAssert.True(match.Hero.SpellCooldowns[2] > 5, "Leap is on cooldown");
        match.Foe.Position = new Position2(7950, 7000);
        match.Foe.Health = 1;
        match.Advance(0.5);
        var validation = match.CanCast(0, match.Foe);
        TestAssert.True(match.Cast(0, match.Foe), $"Q finishes the champion ({validation})");
        match.Advance(1.0);
        TestAssert.True(!match.Foe.Alive, "the champion died");
        TestAssert.True(match.Hero.SpellCooldowns[2] < 0.01, $"Leap's cooldown is reset ({match.Hero.SpellCooldowns[2]})");
    }

    [Check("authored150.khazix-evolved-r-casts-three-times-and-reduces-damage-in-stealth")]
    public static void Camouflage()
    {
        using var match = Arena();
        Evolve(match, 3);
        match.Foe.Position = new Position2(9000, 7000);
        for (var cast = 1; cast <= 3; cast++)
        {
            match.Hero.SpellCooldowns[3] = 0;
            TestAssert.True(match.Cast(3), $"R cast {cast}");
            match.Advance(0.3);
            TestAssert.Equal(cast < 3, Buff(match.Hero, "KhazixR") is not null, $"the window is open after cast {cast} only while casts remain");
        }
        var before = match.Hero.Health;
        var combat = (ISpellCombatService)typeof(SpellSystem).GetField("_combat",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(match.Runtime.Spells)!;
        combat.ApplyDamage(match.Foe, match.Hero, 100, DamageType.True, DamageSourceKind.Spell);
        var taken = before - match.Hero.Health;
        TestAssert.Near(100 * (1 - Effect("KhazixR", 4, 1) / 100.0), taken, 0.5, "stealthed: Effect4 percent less damage");
    }

    private static ISpellCombatService Combat(Match match) => (ISpellCombatService)typeof(SpellSystem).GetField("_combat",
        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(match.Runtime.Spells)!;

    private static Match Hunt()
    {
        var match = new Match("Khazix", foeChampion: "Rengar");
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7150, 7000);
        return match;
    }

    [Check("authored150.khazix-the-hunt-starts-at-level-16-and-killing-rengar-gives-a-fourth-point")]
    public static void HuntWon()
    {
        using var match = Hunt();
        match.Advance(0.5);
        TestAssert.True(Buff(match.Hero, "KhazixHunt") is null, "no hunt before level 16");
        match.Hero.Level = 16;
        match.Foe.Level = 16;
        match.Advance(0.5);
        TestAssert.True(Buff(match.Hero, "KhazixHunt") is not null, $"Kha'Zix hunts ({Names(match.Hero)})");
        TestAssert.True(Buff(match.Foe, "KhazixHuntEnemy") is not null, $"Rengar is hunted ({Names(match.Foe)})");
        var points = match.Hero.EvolvePoints;
        Combat(match).ApplyDamage(match.Hero, match.Foe, 100000, DamageType.True, DamageSourceKind.Spell);
        match.Advance(0.5);
        TestAssert.Equal(points + 1, match.Hero.EvolvePoints, "one more evolution point");
        TestAssert.True(Buff(match.Hero, "KhazixHuntVictoryK") is not null && Buff(match.Hero, "KhazixHunt") is null, $"victory, hunt over ({Names(match.Hero)})");
        TestAssert.True(Buff(match.Foe, "KhazixHuntDefeatR") is not null && Buff(match.Foe, "KhazixHuntEnemy") is null, $"Rengar's defeat ({Names(match.Foe)})");
        match.Advance(2.0);
        TestAssert.True(Buff(match.Hero, "KhazixHunt") is null, "the hunt does not start again");
    }

    [Check("authored150.khazix-the-hunt-lost-to-rengar-gives-no-point")]
    public static void HuntLost()
    {
        using var match = Hunt();
        match.Hero.Level = 16;
        match.Foe.Level = 16;
        match.Advance(0.5);
        var points = match.Hero.EvolvePoints;
        Combat(match).ApplyDamage(match.Foe, match.Hero, 100000, DamageType.True, DamageSourceKind.Spell);
        match.Advance(0.5);
        TestAssert.True(Buff(match.Foe, "KhazixHuntVictoryR") is not null && Buff(match.Foe, "KhazixHuntEnemy") is null, $"Rengar wins ({Names(match.Foe)})");
        TestAssert.True(Buff(match.Hero, "KhazixHuntDefeatK") is not null && Buff(match.Hero, "KhazixHunt") is null, $"Kha'Zix's defeat ({Names(match.Hero)})");
        TestAssert.Equal(points, match.Hero.EvolvePoints, "no point");
    }

    [Check("authored150.khazix-evolved-slots-carry-their-150-evolution-buffs")]
    public static void EvoBuffs()
    {
        using var match = Arena();
        Evolve(match, 2);
        TestAssert.True(Buff(match.Hero, "KhazixEEvo") is not null, $"Wings' buff ({Names(match.Hero)})");
        TestAssert.True(Buff(match.Hero, "KhazixQEvo") is null, "not Claws'");
    }
    /// <summary>
    /// Riot's 1.0.0.151 player replay 1cadb5b9: each evolution (OverrideCastTime 2.0, CantCancelWhileWindingUp) stopped Kha'Zix, and his
    /// next path came 2.0 s after the cast answer (3 of 3). Ours walked on through the evolution (Discord report, 20 December).
    /// </summary>
    [Check("authored150.khazix-stands-through-an-evolution-and-walks-on-after-it")]
    public static void EvolveStops()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(9000, 9000);
        match.Runtime.Movement.SetMoveOrder(match.Hero.NetId, new Position2(7000, 9500));
        match.Advance(0.3);
        TestAssert.True(match.Hero.Position.Z > 7030, $"he walks first (Z {match.Hero.Position.Z:0})");
        match.Hero.SpellRanks[3] = 1;
        match.Module.OnRankUp(match.Runtime.Spells, match.Hero, 3, 1);
        TestAssert.True(match.Runtime.Spells.Evolve(match.Hero, 1), "W evolves");
        // The passive evolves the slot at its next BuffOnUpdateActions (every 0.25 s).
        match.Advance(0.35);
        var stood = match.Hero.Position;
        match.Advance(1.5);
        TestAssert.True(Math.Abs(match.Hero.Position.Z - stood.Z) < 1.0, $"he stands through the 2.0 s windup ({stood.Z:0} -> {match.Hero.Position.Z:0})");
        match.Advance(1.0);
        TestAssert.True(match.Hero.Position.Z > stood.Z + 100, $"the walk is handed back after it ({stood.Z:0} -> {match.Hero.Position.Z:0})");
    }
}

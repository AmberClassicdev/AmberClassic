using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL, port 150: Shen at 1.0.0.150 (Ki Strike, Vorpal Blade and their buffs written in 150/scripts/Spells, Patches/ShenShadowDash.lua,
/// ShenShadowDashCooldown.lua). Numbers: the player's 150 spell data, Shen's patch history on the League of Legends wiki (V1.0.0.134-146) and his
/// wiki page of 5 November 2012.
/// </summary>
public static class ShenChecks150
{
    private static Match Arena()
    {
        var match = new Match("Shen");
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7100, 7000);
        match.Ally.Position = new Position2(6900, 7200);
        foreach (var unit in new[] { match.Hero, match.Foe, match.Ally })
        {
            unit.Armor = 0.0;
            unit.SpellBlock = 0.0;
        }
        return match;
    }

    /// <summary>Ki Strike: the ready attack adds 4 + 4 x level (+10% bonus health) magic damage, then a 9-second timer that Shen's attacks shorten by 1.5.</summary>
    [Check("authored150.shen-ki-strike-hits-for-its-level-and-its-attacks-shorten-the-timer")]
    public static void KiStrike()
    {
        using var match = Arena();
        match.Advance(1.0);
        TestAssert.True(Buff(match.Hero, "ShenWayOfTheNinjaAura") is not null, "the Ki Strike is ready at the start");
        var health = match.Foe.Health;
        TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), "Shen attacks");
        for (var step = 0; step < 40 && Buff(match.Hero, "ShenWayOfTheNinjaAura") is not null; step++) match.Advance(0.05);
        match.Advance(0.05);
        TestAssert.True(Buff(match.Hero, "ShenWayOfTheNinjaAura") is null, "the attack used the Ki Strike");
        var timer = Buff(match.Hero, "ShenWayOfTheNinjaCooldown");
        TestAssert.True(timer is not null, "its timer runs");
        var lost = health - match.Foe.Health;
        var expected = match.Hero.AttackDamage + 4.0 + 4.0 * match.Hero.Level;
        TestAssert.Near(expected, lost, 1.0, $"attack + {4 + 4 * match.Hero.Level} magic at level {match.Hero.Level} with no bonus health");
        var remaining = timer!.ExpiresAt - match.Now;
        TestAssert.Near(9.0, remaining, 0.2, "the timer is 9 seconds (V1.0.0.140b)");
        match.Advance(0.5);
        TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), "Shen attacks again");
        var before = Buff(match.Hero, "ShenWayOfTheNinjaCooldown")!.ExpiresAt;
        for (var step = 0; step < 40 && Buff(match.Hero, "ShenWayOfTheNinjaCooldown")!.ExpiresAt > before - 1.0; step++) match.Advance(0.05);
        TestAssert.Near(1.5, before - Buff(match.Hero, "ShenWayOfTheNinjaCooldown")!.ExpiresAt, 0.05, "an attack takes 1.5 seconds off the timer");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>Shadow Dash: Effect4 (+50% AP) magic damage to a champion it taunts, and half the physical damage from the taunted unit to Shen.</summary>
    [Check("authored150.shen-shadow-dash-damages-champions-and-halves-their-physical-damage")]
    public static void ShadowDash()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7300, 7000);
        match.Learn(1);
        match.Refill();
        match.Advance(0.5);
        var health = match.Foe.Health;
        TestAssert.True(match.Cast(2, at: new Position2(7700, 7000)), "E casts through the foe");
        for (var step = 0; step < 40 && Buff(match.Foe, "Taunt") is null; step++) match.Advance(0.05);
        TestAssert.True(Buff(match.Foe, "Taunt") is not null, "the foe is taunted");
        var damage = GameData.Default.Spell("ShenShadowDash", 5).EffectNumber(4, 1);
        TestAssert.Near(damage, health - match.Foe.Health, 1.0, $"{damage} magic at rank one (no ability power)");
        TestAssert.True(Buff(match.Foe, "ShenShadowDashCooldown") is not null, "the taunted foe holds the dash's mark");

        var shen = match.Hero.Health;
        TestAssert.True(match.Runtime.SpellCombat.ApplyDamage(match.Foe, match.Hero, 100, DamageType.Physical, DamageSourceKind.Basic), "the foe hits Shen");
        TestAssert.Near(50.0, shen - match.Hero.Health, 0.5, "half the physical damage from the taunted foe");
        shen = match.Hero.Health;
        TestAssert.True(match.Runtime.SpellCombat.ApplyDamage(match.Foe, match.Hero, 100, DamageType.Magic, DamageSourceKind.Spell), "a spell");
        TestAssert.Near(100.0, shen - match.Hero.Health, 0.5, "magic damage is not reduced");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>Vorpal Blade: an allied champion that damages the marked unit heals over time; Shen's own blade does not trigger the mark.</summary>
    [Check("authored150.shen-vorpal-blade-mark-heals-allies-that-hit-it")]
    public static void VorpalBlade()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7400, 7000);
        match.Learn(1);
        match.Refill();
        match.Advance(0.5);
        TestAssert.True(match.Cast(0, match.Foe), "Q casts on the foe");
        for (var step = 0; step < 60 && Buff(match.Foe, "ShenDestabilize") is null; step++) match.Advance(0.05);
        TestAssert.True(Buff(match.Foe, "ShenDestabilize") is not null, "the foe is marked");
        TestAssert.True(Buff(match.Hero, "ShenVorpalStarHeal") is null, "Shen's own blade does not heal him");
        TestAssert.True(match.Runtime.SpellCombat.ApplyDamage(match.Ally, match.Foe, 10, DamageType.Physical, DamageSourceKind.Basic), "the ally hits the foe");
        match.Advance(0.05);
        TestAssert.True(Buff(match.Ally, "ShenVorpalStarHeal") is not null, "the ally heals over time");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }
}

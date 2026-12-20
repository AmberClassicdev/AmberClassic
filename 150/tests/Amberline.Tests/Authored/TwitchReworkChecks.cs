using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Replication;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Twitch's 1.0.0.143 rework on his 1.0.0.132 scripts (150/scripts/Patches, 150/scripts/Spells/Expunge.lua and the
/// BbScriptOverridesLine rows). Expected numbers are read from the player's 150 spell data where the scripts read them.
/// </summary>
public static class TwitchReworkChecks
{
    private static double Effect(string spell, int effect, int rank) => GameData.Default.Spell(spell, 3).EffectNumber(effect, rank);

    private static Match Arena()
    {
        var match = new Match("Twitch", foeChampion: "Orianna");
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7400, 7000);
        match.Foe.SpellBlock = 0.0;
        match.Foe.Armor = 0.0;
        match.Foe.Health = match.Foe.MaxHealth = 5000.0;
        return match;
    }

    [Check("authored150.twitch-ambush-waits-then-hides-him-with-speed-and-ends-with-attack-speed")]
    public static void Ambush()
    {
        using var match = Arena();
        var speed = match.Hero.Speed;
        TestAssert.True(match.Cast(0), "Q accepted");
        match.Advance(1.0);
        TestAssert.True(Buff(match.Hero, "HideInShadows") is null, "not yet invisible after 1 s (the delay is 1.25 s)");
        match.Advance(0.6);
        TestAssert.True(Buff(match.Hero, "HideInShadows") is not null, "invisible after 1.25 s without damage");
        TestAssert.True(VisibilityRules.IsStealthed(match.Hero), "stealthed");
        TestAssert.Near(speed * 1.2, match.Hero.Speed, speed * 0.02, "20% movement speed while invisible");
        // Invisible for Effect2 seconds at rank one (4 s; 132: 10).
        match.Advance(Effect("HideInShadows", 2, 1) - 0.4);
        TestAssert.True(Buff(match.Hero, "HideInShadows") is not null, "still invisible just before Effect2 seconds");
        match.Advance(0.6);
        TestAssert.True(Buff(match.Hero, "HideInShadows") is null, "seen again after Effect2 seconds");
        var after = Buff(match.Hero, "HideInShadowsBuff");
        TestAssert.True(after is not null, "the attack speed buff follows");
        // 5 s in all, as Riot's BuffAdd2 of HideInShadowsBuff carries (151 replays, 111 of 111); the add summed 0.5 + 5 before.
        TestAssert.Near(5.0, after!.TimerSpan, 0.05, "for 5 seconds");
        TestAssert.Near(16.0, match.Hero.SpellCooldowns[0], 0.5, "the cooldown is 16 s from then");
    }

    [Check("authored150.twitch-expunge-deals-physical-damage-per-stack-and-keeps-the-stacks")]
    public static void Expunge()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(1, at: new Position2(7400, 7000)), "W adds two stacks");
        match.Advance(1.0);
        TestAssert.Equal(2, Buff(match.Foe, "DeadlyVenom")?.Stacks ?? 0, "two stacks of Deadly Venom");
        var before = HitsOn(match, "Foe").Count;
        TestAssert.True(match.Cast(2), "E accepted");
        match.Advance(0.5);
        var expected = Effect("Expunge", 2, 1) + 2 * Effect("Expunge", 1, 1);
        var hits = HitsOn(match, "Foe").Skip(before).Where(hit => Math.Abs(hit.Raw - expected) < 0.5).ToList();
        TestAssert.Equal(1, hits.Count, $"one Expunge hit of Effect2 + 2 x Effect1 = {R(expected)} (no ability power or bonus attack damage here)");
        TestAssert.Equal(2, Buff(match.Foe, "DeadlyVenom")?.Stacks ?? 0, "the stacks stay (1.0.0.143)");
    }

    [Check("authored150.twitch-deadly-venom-deals-two-per-stack-at-level-one")]
    public static void DeadlyVenom()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(1, at: new Position2(7400, 7000)), "W adds two stacks");
        match.Advance(3.5);
        var ticks = HitsOn(match, "Foe").Where(hit => hit.Raw > 0).ToList();
        TestAssert.True(ticks.Count >= 2, "the venom ticks");
        TestAssert.Near(4.0, ticks[^1].Raw, 0.01, "two stacks at 2 each (1.0.0.143; 132: 2.5)");
    }

    [Check("authored150.twitch-spray-and-pray-lasts-seven-seconds-with-range-damage-and-falloff")]
    public static void SprayAndPray()
    {
        using var match = Arena();
        var range = match.Hero.AttackRange;
        var damage = match.Hero.AttackDamage;
        TestAssert.True(match.Cast(3), "R accepted");
        match.Advance(0.5);
        TestAssert.Near(range + Effect("FullAutomatic", 5, 1), match.Hero.AttackRange, 1.0, "Effect5 bonus range (300)");
        TestAssert.Near(damage + Effect("FullAutomatic", 1, 1), match.Hero.AttackDamage, 0.01, "Effect1 bonus attack damage (20)");

        // A bolt through two units: the second takes 80%. They stand 500 apart, so the bolt reaches them in different steps (two units it reaches
        // in the same step are taken in the engine's order, not by distance).
        var behind = Enemy(match, "Behind", new Position2(7900, 7000));
        behind.Armor = 0.0;
        match.Hero.AttackCooldown = 0.0;
        TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), "attack the foe");
        match.Advance(1.0);
        var first = HitsOn(match, "Foe").Where(hit => hit.Raw > 0).ToList();
        var second = HitsOn(match, "Behind").Where(hit => hit.Raw > 0).ToList();
        TestAssert.True(first.Count >= 1 && second.Count >= 1, $"both units are hit ({first.Count}, {second.Count})");
        TestAssert.Near(0.8 * first[0].Raw, second[0].Raw, 0.5, $"the second unit takes 20% less (foe {string.Join(",", first)}; behind {string.Join(",", second)})");

        match.Advance(7.0 - 1.5 + 0.3);
        TestAssert.True(Buff(match.Hero, "FullAutomatic") is null, "over after 7 s");
        TestAssert.Near(range, match.Hero.AttackRange, 1.0, "the range is back");
    }
}

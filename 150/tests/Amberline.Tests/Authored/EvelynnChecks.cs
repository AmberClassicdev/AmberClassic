using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Replication;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Evelynn's 1.0.0.150 kit as written in 150/scripts (the 150 client ships no gameplay script for her remade kit). Expected
/// numbers are read from the player's spell data, as the scripts read them; the 40% attack damage ratios are the 1.0.0.143 notes'.
/// </summary>
public static class EvelynnChecks
{
    private static double Effect(string spell, int effect, int rank) => GameData.Default.Spell(spell, 3).EffectNumber(effect, rank);
    private static double Ratio(string spell) => GameData.Default.Spell(spell, 5).Coefficient;

    private static Match Arena(int rank = 1)
    {
        var match = new Match("Evelynn", foeChampion: "Orianna");
        match.Learn(rank);
        match.GiveAbilityPower();
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7300, 7000);
        match.Foe.SpellBlock = 0.0;
        return match;
    }

    [Check("authored150.evelynn-shadow-walk-stealths-after-six-quiet-seconds-and-breaks-on-attack")]
    public static void ShadowWalk()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(9000, 7000);
        match.Advance(5.0);
        TestAssert.True(Buff(match.Hero, "EvelynnStealthMarker") is null, "still revealed 5 s in");
        match.Advance(1.5);
        TestAssert.True(Buff(match.Hero, "EvelynnStealthMarker") is not null, $"stealthed after 6 s ({Names(match.Hero)})");
        TestAssert.True(VisibilityRules.IsStealthed(match.Hero), "the stealth status is set");
        TestAssert.True(match.Log.Effects.Any(line => line.Contains("evelyn_invis_cas.troy", StringComparison.OrdinalIgnoreCase)), "evelyn_invis_cas.troy as she vanishes");
        match.Hero.Mana = 0;
        match.Advance(3.0);
        TestAssert.True(match.Hero.Mana >= 0.029 * match.Hero.MaxMana, $"1% of max mana a second in stealth ({match.Hero.Mana} of {match.Hero.MaxMana})");
        match.Foe.Position = new Position2(7150, 7000);
        TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), "attack queued");
        match.Advance(1.0);
        TestAssert.True(Buff(match.Hero, "EvelynnStealthMarker") is null && !VisibilityRules.IsStealthed(match.Hero), "the attack reveals her");
        TestAssert.True(Buff(match.Hero, "ShadowWalkRevealedDebuff") is not null, "for 6 s");
        TestAssert.True(Buff(match.Foe, "EvelynnHateSpikeMarker") is not null, "and marks the target for Hate Spike");
        TestAssert.True(match.Log.Effects.Any(line => line.Contains("evelyn_invis_exit_cas.troy", StringComparison.OrdinalIgnoreCase)), "evelyn_invis_exit_cas.troy as she shows");
    }

    [Check("authored150.evelynn-hate-spike-hits-the-line-toward-the-closest-enemy-and-stacks-dark-frenzy")]
    public static void HateSpike()
    {
        using var match = Arena();
        var behind = Enemy(match, "Behind", new Position2(7550, 7000));
        behind.SpellBlock = 0;
        var aside = Enemy(match, "Aside", new Position2(7000, 7350));
        aside.SpellBlock = 0;
        // No item: no bonus attack damage, so the 40% of bonus AD adds nothing (the base AD does not count).
        var expected = Effect("EvelynnQ", 1, 1) + Ratio("EvelynnQ") * match.Hero.AbilityPower;
        TestAssert.True(match.Cast(0), "Q casts with an enemy near");
        match.Advance(1.5);
        TestAssert.Near(expected, HitsOn(match, "Foe").Single().Dealt, 0.05, "the closest enemy takes Effect1 + Coefficient x AP + 40% bonus AD");
        TestAssert.Equal(1, HitsOn(match, "Behind").Count, "the line goes on through the unit behind it");
        TestAssert.Equal(0, HitsOn(match, "Aside").Count, "and misses a unit off the line");
        var spikes = match.Log.Effects.Count(line => line.Contains("evelynn_q_mis.troy", StringComparison.OrdinalIgnoreCase));
        TestAssert.True(spikes >= 4, $"spikes are raised along the line ({spikes})");
        TestAssert.True(Buff(match.Hero, "EvelynnWPassive") is not null, "a champion hit gives a Dark Frenzy stack");
        match.Advance(0.3);
        var frenzy = Vars(match, match.Hero, "EvelynnWPassive");
        TestAssert.True(frenzy["Glow1"] is double glow && glow > 0, "evelynn_w_passive_01.troy is sent for the first stack");
        TestAssert.Equal(1, match.Log.Effects.Count(line => line.Contains("evelynn_w_passive_0", StringComparison.OrdinalIgnoreCase)),
            "one glow for the one stack");
    }

    private static Amberline.Scripting.BuildingBlocks.Runtime.BbTable Vars(Match match, Entity unit, string name)
    {
        var buff = unit.Buffs.Single(item => item.Name == name);
        return (match.Module.Buffs!.InstanceOf(buff) ?? throw new InvalidOperationException($"{name} runs as a script")).InstanceVars;
    }

    [Check("authored150.evelynn-stealth-ring-shows-for-her-while-no-enemy-champion-is-near")]
    public static void StealthRing()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(9000, 7000);
        // The marker's update hook, which sends the ring, runs on her quarter-second pass (Riot 150 replays, BbBuffRuntime.OnTick).
        match.Advance(6.8);
        var ring = Vars(match, match.Hero, "EvelynnStealthMarker");
        TestAssert.True(ring["RingOn"] is true && ring["Ring"] is double id && id > 0, "evelynn_ring_green.troy is sent while she is hidden");
        match.Foe.Position = new Position2(7500, 7000);
        match.Advance(0.5);
        TestAssert.True(Vars(match, match.Hero, "EvelynnStealthMarker")["RingOn"] is false, "it goes while an enemy champion is within 700");
        match.Foe.Position = new Position2(9000, 7000);
        match.Advance(0.5);
        TestAssert.True(Vars(match, match.Hero, "EvelynnStealthMarker")["RingOn"] is true, "and comes back after");
    }

    [Check("authored150.evelynn-warning-eye-above-nearby-enemies-and-exclamation-over-her-when-seen")]
    public static void WarningEyeAndExclamation()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(9000, 7000);
        match.Advance(6.5);
        TestAssert.True(Buff(match.Hero, "EvelynnStealthMarker") is not null, "stealthed");
        TestAssert.True(Buff(match.Foe, "EvelynnWarning") is null, "no eye on an enemy champion 2000 away");
        match.Foe.Position = new Position2(7900, 7000);
        match.Advance(0.5);
        var warning = Vars(match, match.Foe, "EvelynnWarning");
        TestAssert.Equal(1.0, warning["Color"], "a yellow eye above the champion 900 away");
        TestAssert.True(warning["Eye"] is double eye && eye > 0, "evelynn_yelloweye.troy is sent");
        TestAssert.True(match.Foe.Buffs.Single(buff => buff.Name == "EvelynnWarning").Payload.ServerOnlyMarker, "the warning itself never goes on the wire (Riot's never did)");
        TestAssert.True(Buff(match.Hero, "ShadowWalkRevealedWarning") is null, "no exclamation while she is hidden");
        TestAssert.True(VisibilityRules.IsStealthed(match.Hero) && !match.Runtime.Spells.CanSeeTarget(match.Foe, match.Hero), "he does not see her");
        match.Foe.Position = new Position2(7400, 7000);
        match.Advance(0.5);
        TestAssert.True(match.Runtime.Spells.CanSeeTarget(match.Foe, match.Hero), "within 700 he sees her");
        TestAssert.Equal(2.0, Vars(match, match.Foe, "EvelynnWarning")["Color"], "the eye turns red");
        TestAssert.True(Buff(match.Hero, "ShadowWalkRevealedWarning") is not null, "the exclamation is over her");
        TestAssert.True(Vars(match, match.Hero, "ShadowWalkRevealedWarning")["Yikes"] is double yikes && yikes > 0, "evelynn-yikes.troy is sent");
        match.Foe.Position = new Position2(9000, 7000);
        match.Advance(1.0);
        TestAssert.True(Buff(match.Foe, "EvelynnWarning") is null, "the eye goes when he leaves");
        TestAssert.True(Buff(match.Hero, "ShadowWalkRevealedWarning") is null, "and the exclamation");
    }

    [Check("authored150.evelynn-in-a-bush-is-not-revealed-by-an-enemy-outside-it")]
    public static void BushKeepsHerHidden()
    {
        using var match = Arena();
        var grid = NavigationGrid.LoadDefault();
        // A brush spot with open, walkable floor 400 to its west (scanned: no fixed coordinate is assumed of the grid).
        var brush = Enumerable.Range(10, 130).SelectMany(x => Enumerable.Range(10, 130).Select(z => new Position2(x * 100.0, z * 100.0)))
            .First(p => grid.IsMovementWalkable(p) && grid.BrushIdAt(p, 120) is not null && grid.BrushIdAt(p + new Position2(-100, 0), 120) is not null &&
                        grid.IsMovementWalkable(p + new Position2(-400, 0)) && grid.BrushIdAt(p + new Position2(-400, 0), 120) is null);
        match.Hero.Position = brush;
        match.Foe.Position = brush + new Position2(-3000, 0);
        match.Advance(6.5);
        TestAssert.True(Buff(match.Hero, "EvelynnStealthMarker") is not null, "stealthed in the bush");
        match.Foe.Position = brush + new Position2(-400, 0);
        match.Advance(0.5);
        TestAssert.True(!match.Runtime.Spells.CanSeeTarget(match.Foe, match.Hero), "an enemy 400 away outside the bush does not see her");
        TestAssert.Equal(1.0, Vars(match, match.Foe, "EvelynnWarning")["Color"], "the eye stays yellow");
        TestAssert.True(Buff(match.Hero, "ShadowWalkRevealedWarning") is null, "no exclamation");
        TestAssert.True(Vars(match, match.Hero, "EvelynnStealthMarker")["RingOn"] is true, "the ring stays");
        match.Foe.Position = brush + new Position2(-100, 0);
        match.Advance(0.5);
        TestAssert.True(match.Runtime.Spells.CanSeeTarget(match.Foe, match.Hero), "an enemy in the bush with her sees her");
        TestAssert.Equal(2.0, Vars(match, match.Foe, "EvelynnWarning")["Color"], "the eye turns red");
    }

    [Check("authored150.evelynn-hate-spike-prefers-the-unit-she-attacked")]
    public static void HateSpikePrefersAttacked()
    {
        using var match = Arena();
        var aside = Enemy(match, "Aside", new Position2(7000, 7120));
        aside.SpellBlock = 0;
        match.Foe.Position = new Position2(7000, 6750);
        TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, aside), "attack on the farther unit");
        match.Advance(1.5);
        TestAssert.True(Buff(aside, "EvelynnHateSpikeMarker") is not null, "the attacked unit is marked");
        aside.Position = new Position2(7000, 7350);
        match.Refill();
        TestAssert.True(match.Cast(0), "Q casts");
        match.Advance(1.5);
        TestAssert.True(HitsOn(match, "Aside").Any(hit => hit.Kind == "SpellAoe"), "the spike goes to the marked unit, 350 away");
        TestAssert.Equal(0, HitsOn(match, "Foe").Count, "not to the closer one, 250 away");
    }

    [Check("authored150.evelynn-dark-frenzy-hastes")]
    public static void DarkFrenzy()
    {
        using var match = Arena();
        match.Advance(0.5);
        var before = match.Hero.Speed;
        TestAssert.True(match.Cast(1), "W casts");
        match.Advance(0.8);
        var haste = Effect("EvelynnW", 3, 1) / 100.0;
        TestAssert.True(Buff(match.Hero, "EvelynnW") is not null, $"the haste buff is on ({Names(match.Hero)})");
        TestAssert.True(match.Log.Effects.Any(line => line.Contains("evelynn_w_cas.troy", StringComparison.OrdinalIgnoreCase)), $"the cast effect is sent ({string.Join("; ", match.Log.Effects)})");
        TestAssert.True(match.Log.Animations.Any(line => line.EndsWith(" Spell2")), $"the server plays Spell2 (Instacast: the client plays none) ({string.Join("; ", match.Log.Animations)})");
        TestAssert.Near(before * (1 + haste), match.Hero.Speed, 1.0, $"Effect3 percent movement speed ({before} -> {match.Hero.Speed})");
    }

    [Check("authored150.evelynn-ravage-strikes-twice-and-gives-attack-speed")]
    public static void Ravage()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7150, 7000);
        var strike = Effect("EvelynnE", 1, 1) + Ratio("EvelynnE") * match.Hero.AbilityPower;
        TestAssert.True(match.Cast(2, match.Foe), "E casts");
        match.Advance(1.0);
        var spells = HitsOn(match, "Foe").Where(hit => hit.Kind == "Spell").ToList();
        TestAssert.Equal(2, spells.Count, "two strikes");
        TestAssert.Near(strike, spells[0].Dealt, 0.05, "each Effect1 + Coefficient x AP (no bonus AD here)");
        TestAssert.Near(strike, spells[1].Dealt, 0.05, "the second strike deals the same");
        // Riot's 1.0.0.151 traffic: the second 0x62 comes 0.03 to 0.29 s after the first, on the target's next pass (every 0.267 s).
        var gap = spells[1].At - spells[0].At;
        TestAssert.True(gap > 0.0 && gap <= 0.27, $"the second strike lands on the target's next pass ({gap})");
        TestAssert.Equal(2, Buff(match.Hero, "EvelynnWPassive")?.Stacks ?? 0, "a champion hit by both strikes gives two Dark Frenzy stacks");
        TestAssert.Equal(2, match.Log.Effects.Count(line => line.Contains("evelynn_w_passive_0", StringComparison.OrdinalIgnoreCase)),
            $"a glow per stack, _01 and _02 ({string.Join("; ", match.Log.Effects)})");
        TestAssert.Equal(2, match.Log.Effects.Count(line => line.Contains("Evelynn_E_tar", StringComparison.OrdinalIgnoreCase)),
            "Evelynn_E_tar.troy twice: the script's and the record's hit effect, as Riot sends them");
        TestAssert.True(Buff(match.Hero, "EvelynnE") is not null, "the attack speed buff is on");
    }

    [Check("authored150.evelynn-agonys-embrace-takes-max-health-percent-slows-and-shields")]
    public static void AgonysEmbrace()
    {
        using var match = Arena(1);
        var fraction = (Effect("EvelynnR", 1, 1) + Ratio("EvelynnR") * match.Hero.AbilityPower) / 100.0;
        var expected = fraction * match.Foe.MaxHealth;
        TestAssert.True(match.Cast(3, at: match.Foe.Position), "R casts at the champion");
        match.Advance(0.4);
        TestAssert.True(HitsOn(match, "Foe").Count == 1 && Buff(match.Hero, "EvelynnRShield") is null,
            "the shield waits after the hit (Riot 1.0.0.151: 0.38 to 0.62 s, mean 0.48)");
        match.Advance(0.65);
        TestAssert.Near(expected, HitsOn(match, "Foe").Single().Dealt, 0.05, "(Effect1 + 1% per 100 AP) of maximum health");
        TestAssert.True(Buff(match.Foe, "EvelynnRSlow") is not null, "the champion is slowed");
        TestAssert.True(Buff(match.Hero, "EvelynnRShield") is not null, "Evelynn is shielded for the champion hit");
    }
}

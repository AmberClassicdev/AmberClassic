using Amberline.Core;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: what Kha'Zix's written scripts (150/scripts; NOT RETAIL) send beside their numbers: the clips of the 150 animation file, the
/// spike spells of the 150 character record and the effects the 150 stubs preload.
/// </summary>
public static class Authored150KhazixPresentationChecks
{
    private static Match Arena(double foeAt)
    {
        var match = new Match("Khazix", foeChampion: "Orianna");
        match.Learn(5);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7000 + foeAt, 7000);
        match.Ally.Position = new Position2(3000, 3000);
        match.Refill();
        return match;
    }

    private static List<string> Effects(Match match) => match.Log.EffectCalls.Select(e => e.Name.ToLowerInvariant()).ToList();

    private static void Evolve(Match match, int slot)
    {
        match.Module.OnRankUp(match.Runtime.Spells, match.Hero, 3, match.Hero.SpellRanks[3]);
        TestAssert.True(match.Runtime.Spells.Evolve(match.Hero, slot), $"slot {slot} evolves ({match.Hero.EvolvePoints} points)");
        match.Advance(0.5);
    }

    [Check("scripting.authored150-khazix-leap-plays-its-landing-clips-and-trail")]
    public static void Leap()
    {
        using var match = Arena(500);
        TestAssert.True(match.Cast(2, null, at: match.Foe.Position), "Leap casts");
        match.Advance(1.0);
        var clips = string.Join(" | ", match.Log.Animations);
        var landing = match.Log.Animations.FindIndex(a => a.Contains("Spell3_landing"));
        var standup = match.Log.Animations.FindIndex(a => a.Contains("Spell3_standup"));
        TestAssert.True(landing >= 0 && standup > landing, $"Spell3_landing before the landing, then Spell3_standup ({clips})");
        var trail = match.Log.EffectCalls.FirstOrDefault(e => e.Name.Equals("khazix_e_cas.troy", StringComparison.OrdinalIgnoreCase));
        TestAssert.True(trail is not null && trail.Bind == match.Hero.NetId, $"khazix_e_cas.troy on Kha'Zix ({string.Join(", ", Effects(match))})");
        TestAssert.True(Effects(match).Contains("khazix_e_land.troy"), "the landing effect");
        // Riot's 1.0.0.151 server killed khazix_e_cas at the landing (295 of 295 leaps); Mecha Kha'Zix's rocket glow in it never ends by itself.
        TestAssert.True(match.Log.Killed.Contains(trail!.Id), "the trail is killed at the landing");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-khazix-unseen-threat-lights-his-hands-and-changes-his-attack-clip")]
    public static void UnseenThreat()
    {
        using var match = Arena(150);
        TestAssert.True(match.Cast(3, match.Hero), "Void Assault casts");
        match.Advance(0.2);
        var effects = Effects(match);
        foreach (var name in new[] { "khazix_p_damage_buf_l.troy", "khazix_p_damage_buf_r.troy", "khazix_r_invis_cas.troy", "khazix_r_self_cas.troy" })
            TestAssert.True(effects.Contains(name), $"{name} is shown ({string.Join(", ", effects)})");
        TestAssert.True(!match.Hero.ScriptAnimationOverrides.ContainsKey("attack1"),
            "Unseen Threat ready leaves his attack clip alone until he swings at a champion (Riot 1.0.0.151)");
        match.Advance(1.2);
        TestAssert.True(Effects(match).Contains("khazix_r_invis_end.troy"), "the stealth's end effect");
        var skin = match.Log.EffectCalls.First(e => e.Name.Equals("khazix_r_self_cas.troy", StringComparison.OrdinalIgnoreCase));
        TestAssert.True(match.Log.Killed.Contains(skin.Id), "the stealth's own effect ends with it");
        match.Hero.HeroAutoAcquire = true;
        match.Advance(1.5);
        TestAssert.True(Buff(match.Hero, "KhazixPDamage") is null, "the attack spends Unseen Threat");
        TestAssert.True(Effects(match).Contains("khazix_p_tar.troy"), "Unseen Threat's hit effect");
        var left = match.Log.EffectCalls.First(e => e.Name.Equals("khazix_p_damage_buf_l.troy", StringComparison.OrdinalIgnoreCase));
        TestAssert.True(match.Log.Killed.Contains(left.Id), "the hands' glow ends");
        TestAssert.True(match.Hero.ScriptAnimationOverrides.TryGetValue("attack1", out var clip) && clip == "Attack1_Passive"
            && match.Hero.ScriptAnimationOverrides.TryGetValue("attack2", out var clip2) && clip2 == "Attack1_Passive",
            "the attack that spent it played Attack1_Passive");
        match.Advance(2.0);
        TestAssert.True(!match.Hero.ScriptAnimationOverrides.ContainsKey("attack1") && !match.Hero.ScriptAnimationOverrides.ContainsKey("attack2"),
            "his next attack takes his own clips back");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    // Discord report of 20 December 2026 ("Basic attacks uses the crit animation"): with Unseen Threat ready, Riot's 1.0.0.151 server never
    // changed his clip for an attack on a minion or a monster.
    [Check("scripting.authored150-khazix-unseen-threat-keeps-his-own-clip-on-a-minion")]
    public static void UnseenThreatOnAMinion()
    {
        using var match = Arena(3000);
        match.Advance(0.5);
        TestAssert.True(Buff(match.Hero, "KhazixPDamage") is not null, "Unseen Threat is ready");
        Enemy(match, "Caster", new Position2(7150, 7000));
        match.Hero.HeroAutoAcquire = true;
        match.Advance(3.0);
        TestAssert.True(HitsOn(match, "Caster").Count >= 2, $"he attacks the minion ({HitsOn(match, "Caster").Count} hits)");
        TestAssert.True(Buff(match.Hero, "KhazixPDamage") is not null, "a minion does not spend it");
        TestAssert.True(!match.Hero.ScriptAnimationOverrides.ContainsKey("attack1") && !match.Hero.ScriptAnimationOverrides.ContainsKey("attack2"),
            "his attacks on the minion keep his own clips");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-khazix-evolutions-show-the-evolved-parts-and-fire-the-150-spike-spells")]
    public static void Evolutions()
    {
        using var match = Arena(1500);
        Evolve(match, 0);
        TestAssert.True(match.Hero.ScriptAnimationOverrides.TryGetValue("hide_claws", out var claws) && claws == "NONE", "the claws are no longer hidden");
        Evolve(match, 1);
        TestAssert.True(match.Hero.ScriptAnimationOverrides.TryGetValue("hide_spikes", out var spikes) && spikes == "NONE"
            && match.Hero.ScriptAnimationOverrides.TryGetValue("spell2", out var w) && w == "Spell2_evo", "the spikes show and W plays Spell2_evo");
        Evolve(match, 2);
        TestAssert.True(match.Hero.ScriptAnimationOverrides.TryGetValue("hide_wings", out var wings) && wings == "NONE"
            && match.Hero.ScriptAnimationOverrides.TryGetValue("spell3", out var e) && e == "Spell3_evo", "the wings show and E plays Spell3_evo");
        var casts = string.Join(" | ", match.Log.Casts.Select(c => c.Slot));
        TestAssert.Equal(3, match.Log.Casts.Count(c => c.Slot == 46), $"each evolution casts its spell from the free extra slot ({casts})");

        var ready = Buff(match.Hero, "KhazixPDamage") is not null;
        var before = match.Log.Casts.Count;
        TestAssert.True(match.Cast(1, null, at: match.Foe.Position), "Void Spike casts");
        match.Advance(0.5);
        var spikes3 = match.Log.Casts.Skip(before).Select(c => (int)c.Slot).Where(s => s >= 42).OrderBy(s => s).ToList();
        TestAssert.True(spikes3.SequenceEqual(ready ? new[] { 44, 44, 44 } : new[] { 42, 43, 43 }),
            $"without Unseen Threat one KhazixWMissile and two KhazixWMissileSides, with it three enhanced spikes (ready {ready}: {string.Join(",", spikes3)})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-khazix-evolved-void-spike-with-unseen-threat-fires-the-enhanced-spikes")]
    public static void EnhancedSpikes()
    {
        using var match = Arena(400);
        Evolve(match, 1);
        TestAssert.True(match.Cast(3, match.Hero), "Void Assault casts (Unseen Threat)");
        match.Advance(0.1);
        match.Refill();
        var before = match.Log.Casts.Count;
        TestAssert.True(match.Cast(1, null, at: match.Foe.Position), "Void Spike casts");
        match.Advance(1.0);
        var slots = match.Log.Casts.Skip(before).Select(c => (int)c.Slot).Where(s => s >= 42).ToList();
        TestAssert.True(slots.Count == 3 && slots.All(s => s == 44), $"three KhazixWMissileSidesEnhanced ({string.Join(",", slots)})");
        var effects = Effects(match);
        foreach (var name in new[] { "khazix_w_detonate_enhanced.troy", "khazix_p_tar.troy" })
            TestAssert.True(effects.Contains(name), $"{name} is shown ({string.Join(", ", effects)})");
        // Riot's 1.0.0.151 servers never sent the spike-rack cast effects (509 Void Spike casts in the 2012 replays).
        TestAssert.True(!effects.Contains("khazix_w_cas_l.troy") && !effects.Contains("khazix_w_cas_r.troy"), "no khazix_w_cas_l/r");
        TestAssert.True(Buff(match.Foe, "KhazixPSlow") is not null, "the enemy struck is slowed");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }
}

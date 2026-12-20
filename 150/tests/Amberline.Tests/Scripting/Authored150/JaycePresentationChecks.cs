using Amberline.Core;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: what Jayce's written scripts (150/scripts; NOT RETAIL) send beside their numbers: the leap's locked clip and its flight
/// time, and the effects the 150 stubs preload for Lightning Field, the transform and the cannon's shred.
/// </summary>
public static class Authored150JaycePresentationChecks
{
    private static Match Arena(double foeAt)
    {
        var match = new Match("Jayce", foeChampion: "Orianna");
        match.Learn(5);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7000 + foeAt, 7000);
        match.Ally.Position = new Position2(3000, 3000);
        match.Refill();
        return match;
    }

    private static void Shown(Match match, params string[] names)
    {
        var effects = match.Log.EffectCalls.Select(e => e.Name.ToLowerInvariant()).ToList();
        foreach (var name in names) TestAssert.True(effects.Contains(name), $"{name} is shown ({string.Join(", ", effects)})");
    }

    [Check("scripting.authored150-jayce-to-the-skies-locks-spell1-and-lands-in-about-0-4-s")]
    public static void Leap()
    {
        foreach (var gap in new[] { 250.0, 550.0 })
        {
            using var match = Arena(gap);
            TestAssert.True(match.Cast(0, match.Foe), "To the Skies! casts");
            match.Advance(0.3);
            TestAssert.True(Buff(match.Hero, "JayceToTheSkiesLock") is not null, $"still in the air after 0.3 s from {gap}");
            match.Advance(0.2);
            TestAssert.True(Buff(match.Hero, "JayceToTheSkiesLock") is null, $"landed within 0.5 s from {gap}");
            var clips = string.Join(" | ", match.Log.Animations);
            var play = match.Log.Animations.FindIndex(a => a.Contains("play") && a.Contains("Spell1"));
            var stop = match.Log.Animations.FindIndex(a => a.Contains("stop"));
            TestAssert.True(play >= 0 && stop > play, $"Spell1 played at the cast and unlocked at the landing ({clips})");
            Shown(match, "jayce_jump_reticle.troy", "jayce_jump_land.troy");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
        }
    }

    [Check("scripting.authored150-jayce-field-transform-and-shred-show-the-150-client-effects")]
    public static void Effects()
    {
        using var match = Arena(150);
        TestAssert.True(match.Cast(1, match.Hero), "Lightning Field casts");
        match.Advance(0.2);
        Shown(match, "jaycestaticstormshock.troy", "jaycestaticstorm_aura.troy");
        var shock = match.Log.EffectCalls.First(e => e.Name.Equals("jaycestaticstormshock.troy", StringComparison.OrdinalIgnoreCase));
        TestAssert.True(shock.Bone == "C_BUFFBONE_GLB_CHEST_LOC", "on his chest buff bone");
        TestAssert.True(match.Cast(3, match.Hero), "Transform casts");
        match.Advance(0.2);
        Shown(match, "jayce_model_swap_buff_range.troy", "jayce_stance_range.troy", "jayce_stance_range_hammer.troy");
        var glow = match.Log.EffectCalls.First(e => e.Name.Equals("jayce_model_swap_buff_range.troy", StringComparison.OrdinalIgnoreCase));
        match.Hero.HeroAutoAcquire = true;
        match.Advance(2.5);
        TestAssert.True(match.Log.Killed.Contains(glow.Id), "the transform's glow ends with the haste");
        TestAssert.True(match.Log.Buffs.Any(b => b.Contains("JaycePassiveDebuff")), $"the first cannon attack shreds ({string.Join(" | ", match.Log.Buffs)})");
        Shown(match, "jarvandragonstrike_debuff.troy", "jarvandragonstrike_hit.troy");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }
    // RiotZed kit.jayce.e-gate-effects-416 (PlayAnimation ranged_spell3 flags 0 at each gate) and kit.jayce.traffic-416 (a hidden
    // JayceHyperChargeVFX of Hyper Charge's type and 3.6 s, removed with it once the shots are spent): the 150 file of JayceHyperChargeVFX draws
    // the second set of exhaust effects.
    [Check("scripting.authored150-jayce-gate-plays-ranged-spell3-and-hyper-charge-carries-its-vfx-buff")]
    public static void GateAndHyperCharge()
    {
        using var match = Arena(400);
        TestAssert.True(match.Cast(3, match.Hero), "Transform casts");
        match.Advance(0.5);
        TestAssert.True(match.Cast(2, at: new Position2(7200, 7000)), "the gate casts");
        match.Advance(0.5);
        var clips = string.Join(" | ", match.Log.Animations);
        TestAssert.True(match.Log.Animations.Any(a => a.Contains("play") && a.Contains("ranged_spell3")), $"the gate plays ranged_spell3 ({clips})");
        TestAssert.True(match.Cast(1, match.Hero), "Hyper Charge casts");
        match.Advance(0.2);
        var vfx = match.Hero.Buffs.FirstOrDefault(b => b.Name == "JayceHyperChargeVFX");
        TestAssert.True(vfx is not null, $"JayceHyperChargeVFX rides with Hyper Charge ({Names(match.Hero)})");
        for (var shot = 0; shot < 3; shot++)
        {
            TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), $"attack {shot + 1} queued");
            match.Advance(0.6);
        }
        TestAssert.True(Buff(match.Hero, "JayceHyperCharge") is null, "Hyper Charge ends after its shots");
        TestAssert.True(Buff(match.Hero, "JayceHyperChargeVFX") is null, $"and its VFX buff with it ({Names(match.Hero)})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }
}

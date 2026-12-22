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

    private static double Travelled(Match match, Position2 from) =>
        Math.Sqrt(Math.Pow(match.Hero.Position.X - from.X, 2) + Math.Pow(match.Hero.Position.Z - from.Z, 2));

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
            // Off the lattice's axis: a dash along it is stepped aside (MovementSystem.OffClientAxis), which lengthens a leap of 5.
            match.Foe.Position = new Position2(match.Foe.Position.X, match.Foe.Position.Z + 60.0);
            var start = match.Hero.Position;
            TestAssert.True(match.Cast(0, match.Foe), "To the Skies! casts");
            match.Advance(0.3);
            TestAssert.True(Buff(match.Hero, "JayceToTheSkiesLock") is not null, $"still in the air after 0.3 s from {gap}");
            // Riot's 1.0.0.150/151 replays: 0.445 s from every distance; from 250 he leaps where he stands.
            var landed = 0.3;
            for (; landed < 1.0 && Buff(match.Hero, "JayceToTheSkiesLock") is not null; landed += 1.0 / 30.0) match.Advance(1.0 / 30.0);
            TestAssert.True(landed is > 0.4 and < 0.58, $"landed 0.445 s of flight after the cast from {gap} ({landed:0.00} s, at {Travelled(match, start):0.0})");
            TestAssert.Near(gap < 280 ? 5.0 : Math.Sqrt(gap * gap + 3600.0) - 50.0 - match.Hero.CombatRadius - match.Foe.CombatRadius, Travelled(match, start), 4.0, $"the leap from {gap}");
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
        TestAssert.False(match.Log.EffectCalls.Any(e => e.Name.StartsWith("jarvandragonstrike", StringComparison.OrdinalIgnoreCase)),
            "without Jarvan's two effects, which the stub preloads and Riot's server never sent (0 of 73 adds)");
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
    // Riot's 1.0.0.151 server, read from replays of 151 games (150/replays, spellcompare.py; Jayce has no change in 151): Thundering Blow's target
    // effect on the victim's "chest" and "top" bones and its hit effect bound to Jayce on "top"; the stance effects on R_ShoudlerPad (the
    // range hammer's on the weapon); the leap's reticle and landing on no unit; the stance buffs at 250000 s from a transform; the haste 1.5 s
    // to the hammer and 1.25 s to the cannon; the hidden JayceShockBlastWallSound / WallSoundHit of an orb through the gate; and a gate whose
    // detector row spans 712.5 across the aim.
    [Check("scripting.authored150-jayce-effects-buffs-and-gate-width-follow-riot-151-traffic")]
    public static void RiotTraffic()
    {
        using var match = Arena(150);
        TestAssert.True(match.Cast(2, match.Foe), "Thundering Blow casts");
        match.Advance(0.5);
        var calls = match.Log.EffectCalls;
        string Calls() => string.Join(", ", calls.Select(e => $"{e.Name}@{e.Bone} bind={e.Bind}"));
        TestAssert.True(calls.Any(e => e.Name == "jayce_thunderingblow_tar.troy" && e.Bone == "chest" && e.Bind == match.Foe.NetId) &&
                        calls.Any(e => e.Name == "jayce_thunderingblow_tar.troy" && e.Bone == "top" && e.Bind == match.Foe.NetId),
            $"the target effect on the victim's chest and top ({Calls()})");
        TestAssert.True(calls.Any(e => e.Name == "jayce_thunderingblow_hit.troy" && e.Bone == "top" && e.Bind == match.Hero.NetId &&
                                       e.Target == match.Foe.NetId), $"the hit effect on Jayce's top, aimed at the victim ({Calls()})");
        match.Hero.SpellCooldowns[0] = 0;
        match.Foe.Position = new Position2(7400, 7000);
        TestAssert.True(match.Cast(0, match.Foe), "To the Skies! casts");
        match.Advance(0.6);
        TestAssert.True(calls.Any(e => e.Name == "jayce_jump_reticle.troy" && e.Bind == 0 && e.Target == 0), $"the reticle on no unit ({Calls()})");
        TestAssert.True(calls.Any(e => e.Name == "jayce_jump_land.troy" && e.Bind == 0 && e.Target == 0), $"the landing on no unit ({Calls()})");
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7600, 7000);
        TestAssert.True(match.Cast(3, match.Hero), "Transform to the cannon casts");
        match.Advance(0.2);
        TestAssert.True(calls.Any(e => e.Name == "jayce_stance_range.troy" && e.Bone == "R_ShoudlerPad") &&
                        calls.Any(e => e.Name == "jayce_stance_range_hammer.troy" && e.Bone == "Buffbone_Cstm_Weapon_1"), $"the cannon stance bones ({Calls()})");
        string Buffs() => string.Join(" | ", match.Log.Buffs);
        TestAssert.True(match.Log.Buffs.Any(b => b.Contains(" JayceStanceGun ") && b.Contains("dur=250000")), $"the cannon stance for 250000 s ({Buffs()})");
        TestAssert.True(match.Log.Buffs.Any(b => b.Contains(" JaycePassiveHaste ") && b.Contains("dur=1.25")), $"the haste 1.25 s to the cannon ({Buffs()})");
        // The gate at 7200: a line along Z. An ally 420 up the line is 63.75 past a 712.5-wide gate's end (within the 100 of the test), 120
        // past a 600-wide one.
        TestAssert.True(match.Cast(2, at: new Position2(7200, 7000)), "the gate casts");
        match.Ally.Position = new Position2(7200, 7420);
        match.Advance(0.3);
        TestAssert.True(Buff(match.Ally, "JayceAcceleratorChampionBuff") is not null, $"the gate reaches 356.25 each side ({Names(match.Ally)})");
        match.Hero.SpellCooldowns[0] = 0;
        match.Hero.Mana = match.Hero.MaxMana;
        TestAssert.True(match.Cast(0, at: match.Foe.Position), "Shock Blast casts through the gate");
        match.Advance(1.5);
        TestAssert.True(match.Log.Buffs.Any(b => b.Contains(" JayceShockBlastWallSound ")), $"the crossing adds JayceShockBlastWallSound ({Buffs()})");
        TestAssert.True(match.Log.Buffs.Any(b => b.Contains(" JayceShockBlastWallSoundHit ")), $"the blast adds JayceShockBlastWallSoundHit ({Buffs()})");
        match.Hero.SpellCooldowns[3] = 0;
        TestAssert.True(match.Cast(3, match.Hero), "Transform to the hammer casts");
        match.Advance(0.2);
        TestAssert.True(calls.Any(e => e.Name == "jayce_stance_melee.troy" && e.Bone == "R_ShoudlerPad"), $"the hammer stance bone ({Calls()})");
        TestAssert.True(match.Log.Buffs.Any(b => b.Contains(" JayceStanceHammer ") && b.Contains("dur=250000")), $"the hammer stance for 250000 s ({Buffs()})");
        TestAssert.True(match.Log.Buffs.Any(b => b.Contains(" JaycePassiveHaste ") && b.Contains("dur=1.5")), $"the haste 1.5 s to the hammer ({Buffs()})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }
}

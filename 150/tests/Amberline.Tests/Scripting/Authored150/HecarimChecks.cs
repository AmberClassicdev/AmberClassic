using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Simulation.Spells.Bb;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: Hecarim plays from the scripts written for 150 (150/scripts; NOT RETAIL, the 150 client ships his scripts with their PreLoad only).
/// The figures are the 150 inibin numbers the scripts read (HecarimRapidSlash, HecarimW, HecarimRamp, HecarimUlt).
/// </summary>
public static class Authored150HecarimChecks
{
    private static Match Arena(int rank = 5)
    {
        var match = new Match("Hecarim", foeChampion: "Ezreal");
        match.Learn(rank);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7250, 7000);
        match.Ally.Position = new Position2(3000, 3000);
        match.Refill();
        return match;
    }

    private static double Dist(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    [Check("scripting.authored150-hecarim-closure-loads")]
    public static void ClosureLoads()
    {
        var module = new BbChampionModule("Hecarim");
        foreach (var name in new[] { "CharScriptHecarim", "HecarimPassive", "HecarimRapidSlash", "HecarimRapidSlash2", "HecarimW", "HecarimDefileLifeLeech", "HecarimDefileLifeLeechMinion",
                     "HecarimRamp", "HecarimRampSpeed", "HecarimRampAttack", "HecarimRampStunCheck", "HecarimWVFX", "HecarimUlt", "HecarimUltSound", "HecarimUltMissile", "HecarimRampMarker" })
            TestAssert.True(module.ScriptNames.Contains(name, StringComparer.OrdinalIgnoreCase), $"{name} is in the closure");
    }

    [Check("scripting.authored150-hecarim-rampage-cleaves-and-stacks")]
    public static void Rampage()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(0, match.Hero), "Rampage casts");
        match.Advance(0.6);
        var hits = HitsOn(match, "Foe");
        TestAssert.True(hits.Count == 1, $"the foe is cleaved ({string.Join(" | ", match.Log.Hits)})");
        TestAssert.Near(190, hits[0].Raw, 1.0, "190 + 0.6 bonus AD (none) at rank 5");
        TestAssert.True(Buff(match.Hero, "HecarimRapidSlash2") is not null, "a Rampage stack");
        var first = match.Hero.SpellCooldowns[0];
        match.Hero.SpellCooldowns[0] = 0;
        match.Refill();
        TestAssert.True(match.Cast(0, match.Hero), "Rampage casts again");
        match.Advance(0.6);
        TestAssert.True(match.Hero.SpellCooldowns[0] < first - 0.5, $"one stack shortens the cooldown by 1 s ({first:0.00} -> {match.Hero.SpellCooldowns[0]:0.00})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-hecarim-spirit-of-dread-burns-and-heals")]
    public static void SpiritOfDread()
    {
        using var match = Arena();
        match.Hero.Health = match.Hero.MaxHealth - 500;
        var before = match.Hero.Health;
        TestAssert.True(match.Cast(1, match.Hero), "Spirit of Dread casts");
        match.Advance(4.5);
        var ticks = HitsOn(match, "Foe");
        var total = ticks.Sum(hit => hit.Raw);
        TestAssert.Near(260, total, 2.0, $"260 + 0.8 AP (none) over 4 s at rank 5 ({string.Join(" | ", match.Log.Hits)})");
        var dealt = ticks.Sum(hit => hit.Dealt);
        TestAssert.True(match.Hero.Health >= before + 0.29 * dealt, $"Hecarim heals 30% of the damage the foe takes ({before:0} -> {match.Hero.Health:0}, dealt {dealt:0})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-hecarim-spirit-of-dread-shows-the-150-client-effects")]
    public static void SpiritOfDreadPresentation()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(1, match.Hero), "Spirit of Dread casts");
        match.Advance(2.0);
        TestAssert.True(match.Log.Animations.Any(a => a.Contains("Spell2_Upperbody")), "the upper-body clip plays");
        var effects = match.Log.EffectCalls.Select(e => e.Name.ToLowerInvariant()).ToList();
        TestAssert.True(effects.Contains("hecarim_w_cas.troy") && effects.Contains("hecarim_defile.troy") && effects.Contains("hecarim_w_debuff.troy"), "cast, aura and drain effects");
        TestAssert.True(match.Log.EffectCalls.Any(e => e.EnemyName == "hecarim_defile_red.troy"), "the enemy team sees the red aura");
        TestAssert.True(effects.Contains("hecarim_w_heal_buf.troy"), "the syphon reaches Hecarim");
        TestAssert.True(!effects.Contains("hunterscall_eff2.troy"), "no Warwick effect from the record's placeholder");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-hecarim-devastating-charge-speeds-and-knocks-back")]
    public static void DevastatingCharge()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7700, 7000);
        match.Advance(0.3);
        var baseSpeed = match.Hero.Speed;
        TestAssert.True(match.Cast(2, match.Hero), "Devastating Charge casts");
        match.Advance(0.3);
        TestAssert.True(match.Hero.Speed > baseSpeed * 1.2, $"movement speed rises ({baseSpeed:0} -> {match.Hero.Speed:0})");
        match.Hero.HeroAutoAcquire = true;
        var foeBefore = match.Foe.Position;
        for (var i = 0; i < 60 && HitsOn(match, "Foe").Count == 0; i++) match.Advance(0.05);
        match.Advance(0.6);
        var hit = HitsOn(match, "Foe").First();
        // Riot's 1.0.0.151 traffic: one damage packet, the charge's damage alone (no basic attack's damage beside it).
        TestAssert.True(HitsOn(match, "Foe").Count == 1, $"one hit ({string.Join(" | ", match.Log.Hits)})");
        TestAssert.True(hit.Raw > 180 - 1 && hit.Raw < 360 + 1, $"the charged attack deals the charge's 180 to 360 at rank 5 alone ({hit.Raw:0}, AD {match.Hero.AttackDamage:0})");
        TestAssert.True(match.Foe.Buffs.All(b => b.Name != "HecarimRampStunCheck"), "the 0.01 s stun mark is gone");
        TestAssert.True(Buff(match.Hero, "HecarimRampSpeed") is null, "the charge is spent");
        // The charged attack is the client's HecarimRampAttack (ExtraSpell2), and Hecarim charges through the point where the target stood.
        TestAssert.True(match.Log.AttackSlots.Count >= 2, $"the attack is swapped for HecarimRampAttack and restored ({string.Join(" | ", match.Log.AttackSlots)})");
        TestAssert.True(match.Log.Dashes.Any(d => d.Unit == match.Hero.NetId && d.Destination.X > foeBefore.X + 100), "Hecarim charges through the target's point");
        TestAssert.True(match.Hero.Position.X > foeBefore.X + 100, $"Hecarim ends past the point ({match.Hero.Position.X:0})");
        TestAssert.True(match.Foe.Position.X > foeBefore.X + 100, $"the foe is knocked back ({foeBefore.X:0} -> {match.Foe.Position.X:0})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    // the owner, 20/12 (0.1.20): "Hecarim passive doesn't update". The buff tooltip's @f1@ (AD bonus) and @f2@ (share in %) and the Q/E/R
    // spell tooltip values were never set. Riot's 1.0.0.151 traffic (replay 462aa71d1f, Hecarim 0x4000001c): buff (AD, %, 0), Q (0.6, 1.0 x
    // bonus AD), E (0.5, 1.0 x), R (1.0 x).
    [Check("scripting.authored150-hecarim-warpath-tooltips-follow-the-speed")]
    public static void WarpathTooltips()
    {
        using var match = Arena();
        match.Advance(0.6);
        var passive = Buff(match.Hero, "HecarimPassive");
        TestAssert.True(passive is not null, "Warpath is on Hecarim");
        var percent = 100 * (0.1 + 0.025 * Math.Floor(match.Hero.Level / 3.0));
        TestAssert.Near(percent, passive!.Payload.TooltipValue2, 1e-3, $"@f2@ is the share in percent at level {match.Hero.Level}");
        TestAssert.Near(0, passive.Payload.TooltipValue1, 1e-3, "no bonus speed, no AD bonus");
        var baseAd = match.Hero.AttackDamage;
        TestAssert.True(match.Cast(2, match.Hero), "Devastating Charge casts");
        match.Advance(1.0);
        var bonusAd = match.Hero.AttackDamage - baseAd;
        TestAssert.True(passive.Payload.TooltipValue1 > 5, $"@f1@ follows the charge's speed ({passive.Payload.TooltipValue1:0.00}, speed {match.Hero.Speed:0})");
        TestAssert.Near(bonusAd, passive.Payload.TooltipValue1, 2.0, $"@f1@ is the AD Warpath gives (bonus AD {bonusAd:0.00})");
        var q = match.Hero.ScriptSpellTooltips[0];
        var e = match.Hero.ScriptSpellTooltips[2];
        var r = match.Hero.ScriptSpellTooltips[3];
        TestAssert.Near(0.6 * bonusAd, q[0], 2.0, $"Q (+@f1@) = 0.6 bonus AD ({q[0]:0.00})");
        TestAssert.Near(0.5 * bonusAd, e[0], 2.0, $"E (+@f1@) = 0.5 bonus AD ({e[0]:0.00})");
        TestAssert.Near(bonusAd, e[1], 2.0, $"E (+@f2@) = 1.0 bonus AD ({e[1]:0.00})");
        TestAssert.Near(bonusAd, r[0], 2.0, $"R value 1 = bonus AD ({r[0]:0.00})");
        match.Advance(4.0);
        TestAssert.True(passive.Payload.TooltipValue1 < 1, $"@f1@ falls back when the charge ends ({passive.Payload.TooltipValue1:0.00})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    // V1.0.0.144: the flee is faster the closer the enemy is to Hecarim. Riot's 1.0.0.151 replays: +50 % up close, stopped from about 450.
    [Check("scripting.authored150-hecarim-flee-speed-follows-the-distance")]
    public static void FleeSpeed()
    {
        using var match = Arena(rank: 3);
        match.Foe.Position = new Position2(7500, 7000);
        match.Advance(0.3);
        var walk = match.Foe.Speed;
        TestAssert.True(match.Cast(3, match.Foe, at: new Position2(7400, 7000)), "Onslaught of Shadows casts");
        var samples = new List<(double Distance, double Speed)>();
        for (var step = 0; step < 90; step++)
        {
            match.Advance(1.0 / 30.0);
            // The source is moved away at the end: Riot's flees stop from about 450.
            if (samples.Count == 20) match.Hero.Position = new Position2(6900, 7000);
            if (match.Foe.Buffs.Any(buff => buff.Name == "Flee")) samples.Add((Dist(match.Hero.Position, match.Foe.Position), match.Foe.Speed));
        }
        var trace = string.Join(" ", samples.Select(s => $"{s.Distance:0}:{s.Speed:0}"));
        var top = Amberline.Simulation.Stats.HeroStatCalculator.ApplyMovementSoftCaps(walk * 1.5);
        TestAssert.True(samples.Any(s => s.Distance < 210 && Math.Abs(s.Speed - top) < 1), $"+50 % next to Hecarim, {top:0} ({trace})");
        TestAssert.Near(0.0, samples[^1].Speed, 1e-9, $"stopped once far from him ({trace})");
        TestAssert.True(samples.Any(s => s.Distance is > 320 and < 420 && s.Speed > 110 && s.Speed < walk), $"slowed on the way ({trace})");
        TestAssert.Near(walk, match.Foe.Speed, 1e-6, "the speed is back when the flee ends");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-hecarim-onslaught-charges-strikes-and-makes-flee")]
    public static void Onslaught()
    {
        using var match = Arena(rank: 3);
        match.Foe.Position = new Position2(7500, 7000);
        TestAssert.True(match.Cast(3, match.Foe, at: new Position2(7400, 7000)), "Onslaught of Shadows casts");
        var minion = LaneMinion(match, new Position2(7400, 7250));
        minion.MaxHealth = minion.Health = 5000;
        var fled = false;
        var minionFled = false;
        for (var step = 0; step < 20; step++)
        {
            match.Advance(0.1);
            fled |= match.Foe.Buffs.Any(buff => buff.Name == "Flee" && buff.Type == BuffType.Flee);
            minionFled |= minion.Buffs.Any(buff => buff.Type == BuffType.Flee);
        }
        // Riot's 1.0.0.151 traffic: the charge ends on the point.
        TestAssert.True(Dist(match.Hero.Position, new Position2(7400, 7000)) < 30, $"Hecarim charges to the point ({match.Hero.Position})");
        // 1.0.0.150: the shockwave makes the enemies flee from Hecarim (Flee, BUFF_Flee), where a Fear wanders at random.
        TestAssert.True(fled, "the shockwave adds Flee to the enemy");
        TestAssert.True(!match.Foe.Buffs.Any(buff => buff.Name is "Flee" or "Fear"), "the flee has ended after its second, and no Fear was added");
        TestAssert.True(match.Foe.Position.X > 7500 + 150 && Math.Abs(match.Foe.Position.Z - 7000) < 60,
            $"the enemy ran straight away from Hecarim ({match.Foe.Position})");
        TestAssert.True(match.Foe.ForcedMove is null, "the flee's walk is released");
        TestAssert.True(minionFled && minion.Alive, $"a lane minion in the shockwave flees too ({minionFled} alive {minion.Alive} hp {minion.Health} {minion.Position} {string.Join(",", minion.Buffs.Select(b => b.Name))})");
        TestAssert.True(minion.Position.Z > 7250 + 100, $"the minion ran away from Hecarim ({minion.Position})");
        TestAssert.True(minion.ForcedMove is null, "the minion's walk is released");
        var hits = HitsOn(match, "Foe");
        TestAssert.True(hits.Count == 2, $"one rider hit and the shockwave ({string.Join(" | ", match.Log.Hits)})");
        TestAssert.True(hits.Any(h => Math.Abs(h.Raw - 300) < 1) && hits.Any(h => Math.Abs(h.Raw - 200) < 1), "300 from the riders, 200 from the shockwave at rank 3");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    // the owner, 20/12 (0.1.20, TT 17:41): "mon E d'hecarim a passe a travers yi sans le pousser". The charged attack that starts just before
    // Devastating Charge's 4 s run out still lands as the charge's hit, with its knockback.
    [Check("scripting.authored150-hecarim-charge-knocks-back-at-any-gap")]
    public static void ChargeKnocksBackAtAnyGap()
    {
        foreach (var gap in new[] { 300.0, 150.0, 90.0, 40.0, 5.0 })
        foreach (var late in new[] { 1.0, 3.85 })
        {
            using var match = Arena();
            match.Foe.Position = new Position2(9000, 7000);
            match.Advance(0.3);
            TestAssert.True(match.Cast(2, match.Hero), "Devastating Charge casts");
            match.Advance(late);
            match.Foe.Position = new Position2(match.Hero.Position.X + gap, match.Hero.Position.Z + 1);
            var foeBefore = match.Foe.Position;
            match.Hero.HeroAutoAcquire = true;
            for (var i = 0; i < 40 && HitsOn(match, "Foe").Count == 0; i++) match.Advance(0.05);
            var heroAtHit = match.Hero.Position;
            match.Advance(0.6);
            var moved = Dist(foeBefore, match.Foe.Position);
            TestAssert.True(HitsOn(match, "Foe").Count >= 1, $"gap {gap}: Hecarim hits the foe");
            TestAssert.True(moved > 200, $"gap {gap} at {late} s: the foe is knocked back ({moved:0})");
        }
    }

    // Riot's 1.0.0.151 traffic (150/replays/151, 197 casts): the speed rises by 5 % at each pass of the holder, 30 % at once and 75 % from the
    // tenth pass (about 2.35 s), and Hecarim_E_speed_buf is made twice, at the sixth pass (about 1.34 s) and the tenth.
    [Check("scripting.authored150-hecarim-charge-speed-rises-in-steps-with-two-effects")]
    public static void ChargeSpeedSteps()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(3000, 9000);
        match.Advance(0.3);
        var baseSpeed = match.Hero.Speed;
        TestAssert.True(match.Cast(2, match.Hero), "Devastating Charge casts");
        var steps = new List<(double T, double Speed)>();
        for (var t = 0.0; t < 4.5; t += 1.0 / 30.0)
        {
            match.Advance(1.0 / 30.0);
            if (steps.Count == 0 || Math.Abs(steps[^1].Speed - match.Hero.Speed) > 0.01) steps.Add((t, match.Hero.Speed));
        }
        var shown = string.Join(" ", steps.Select(s => $"{s.T:0.00}:{s.Speed:0.0}"));
        TestAssert.True(steps[0].T < 0.1 && steps[0].Speed > baseSpeed * 1.25, $"the first step at once ({shown})");
        var top = steps.Max(s => s.Speed);
        var reached = steps.First(s => s.Speed > top - 0.01).T;
        TestAssert.True(reached > 2.0 && reached < 2.8, $"the top speed from about the tenth pass ({reached:0.00} s: {shown})");
        var rising = steps.TakeWhile(s => s.Speed > baseSpeed + 1).Count();
        TestAssert.True(rising >= 9 && rising <= 11, $"ten steps ({rising}: {shown})");
        var effects = match.Log.EffectCalls.Where(e => e.Name.Equals("hecarim_e_speed_buf.troy", StringComparison.OrdinalIgnoreCase)).ToList();
        TestAssert.Equal(2, effects.Count, "two speed effects");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }
}

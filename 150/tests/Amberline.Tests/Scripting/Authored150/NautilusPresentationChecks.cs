using Amberline.Core;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: what Nautilus's written scripts (150/scripts; NOT RETAIL) send beside their numbers: the clips, the attack spells of the 150
/// character record and the effects the 150 stubs preload.
/// </summary>
public static class Authored150NautilusPresentationChecks
{
    private static Match Arena(double foeAt)
    {
        var match = new Match("Nautilus", foeChampion: "Ezreal");
        match.Learn(5);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7000 + foeAt, 7000);
        match.Ally.Position = new Position2(3000, 3000);
        match.Refill();
        return match;
    }

    [Check("scripting.authored150-nautilus-dredge-line-plays-its-clips-and-chain")]
    public static void DredgeLine()
    {
        using var match = Arena(600);
        TestAssert.True(match.Cast(0, null, at: match.Foe.Position), "Dredge Line casts");
        match.Advance(1.5);
        var clips = string.Join(" | ", match.Log.Animations);
        var idle = match.Log.Animations.FindIndex(a => a.Contains("Spell1_idle"));
        var dash = match.Log.Animations.FindIndex(a => a.Contains("Spell1_dash"));
        TestAssert.True(idle >= 0 && dash > idle, $"Spell1_idle while the anchor flies, then Spell1_dash ({clips})");
        var effects = match.Log.EffectCalls.Select(e => e.Name.ToLowerInvariant()).ToList();
        foreach (var name in new[] { "nautilus_q_mis_tar_base.troy", "nautilus_dusttrail.troy", "nautilus_q_drag_impact.troy" })
            TestAssert.True(effects.Contains(name), $"{name} is shown ({string.Join(", ", effects)})");
        var chain = match.Log.EffectCalls.First(e => e.Name.Equals("nautilus_q_mis_tar_base.troy", StringComparison.OrdinalIgnoreCase));
        TestAssert.True(chain.Bind == match.Foe.NetId && chain.Target == match.Hero.NetId, "the chain runs from the hooked enemy to Nautilus");
        TestAssert.True(match.Log.Killed.Contains(chain.Id), "the chain ends with the pull");
        TestAssert.True(match.Log.Buffs.Any(b => b.Contains("NautilusMinorKnockAway")), "the pull's end throws the enemy back");
        TestAssert.True(Buff(match.Hero, "NautilusFacingFix") is null && match.Hero.ScriptAnimationOverrides.Count == 0, "the hold and its clip overrides are gone");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-nautilus-attacks-with-the-attack-spells-of-the-150-record")]
    public static void AttackSpells()
    {
        using var match = Arena(200);
        match.Hero.HeroAutoAcquire = true;
        match.Advance(1.2);
        TestAssert.True(match.Log.AttackSlots.Count == 1, $"the staggering blow is its own attack spell ({string.Join(" | ", match.Log.AttackSlots)})");
        var effects = match.Log.EffectCalls.Select(e => e.Name.ToLowerInvariant()).ToList();
        TestAssert.True(effects.Contains("nautilus_passive_impact.troy") && effects.Contains("nautilus_passive_root_02.troy"), "the stagger's impact and root effects");
        TestAssert.True(match.Cast(1, match.Hero), "Titan's Wrath casts");
        match.Advance(4.0);
        var slots = match.Log.AttackSlots.Select(s => s.Split(' ')[^1]).Distinct().ToList();
        TestAssert.True(slots.Count >= 3, $"the wrath alternates two more attack spells ({string.Join(" | ", match.Log.AttackSlots)})");
        effects = match.Log.EffectCalls.Select(e => e.Name.ToLowerInvariant()).ToList();
        TestAssert.True(effects.Contains("nautilus_w_aoe_dot_impact.troy") && effects.Contains("nautilus_w_dmg_indicator_base.troy"), "the wrath's splash and burn effects");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-nautilus-riptide-and-depth-charge-show-their-effects")]
    public static void RiptideAndDepthCharge()
    {
        using var match = Arena(300);
        TestAssert.True(match.Cast(2, match.Hero), "Riptide casts");
        match.Advance(1.5);
        TestAssert.Equal(27, match.Log.EffectCalls.Count(e => e.Name.Equals("Nautilus_E_Impact.troy", StringComparison.OrdinalIgnoreCase)), "rings of 8, 9 and 10 geysers");
        TestAssert.True(match.Log.EffectCalls.Any(e => e.Name.Equals("Nautilus_E_impact_unit_tar.troy", StringComparison.OrdinalIgnoreCase)), "the hit unit shows its impact");
        match.Foe.Position = new Position2(7700, 7000);
        TestAssert.True(match.Cast(3, match.Foe), "Depth Charge casts");
        match.Advance(3.0);
        var effects = match.Log.EffectCalls.Select(e => e.Name.ToLowerInvariant()).ToList();
        foreach (var name in new[] { "nautilus_r_target_indicator.troy", "nautilus_r_target_indicator_02.troy", "nautilus_r_sequence_impact.troy", "nautilus_r_sequence_impact_02.troy", "nautilus_r_tar_impact.troy" })
            TestAssert.True(effects.Contains(name), $"{name} is shown");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }
}

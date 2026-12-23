using Amberline.Core;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;
using static Amberline.Tests.BbP132Pins;

namespace Amberline.Tests;

/// <summary>
/// Batch 840 (17 November 2026): the 1.0.0.132 Viktor rule of the Gravity Field stun (131.05, the per-rule check for Viktor). The shipped
/// debuff adds the stun when its third stack lands (both of its branches add it; the W augment changes only the other stack handling).
/// </summary>
public static class BbP132ViktorChecks
{
    // 131.05 (per-rule): Gravity Field's Crushing Gravity stun is added when the field's debuff reaches three stacks.
    [Check("scripting.p132-viktor-gravity-field-stuns-at-three-stacks")]
    public static void GravityFieldStunsAtThreeStacks()
    {
        var debuff = Script("ViktorGravitonFieldDebuff");
        TestAssert.True(Calls(debuff, "BBIf").Any(block => Named(block, "Src1Var") == "Count" && Is(Number(block, "Value2"), 3)),
            "the stun is checked at three stacks of the field's debuff (shipped ViktorGravitonFieldDebuff)");
        TestAssert.True(Calls(debuff, "BBSpellBuffAdd").Any(block => Named(block, "BuffName") == "ViktorGravitonFieldStun" && Named(block, "BuffType") == "BUFF_Stun"),
            "the stun is the ViktorGravitonFieldStun buff (shipped ViktorGravitonFieldDebuff)");
        using var match = new Match("Viktor", foeChampion: "Orianna");
        match.Learn(1);
        match.Refill();
        TestAssert.True(match.Cast(1, at: match.Foe.Position), "W is cast on the foe");
        double? stunned = null;
        for (var waited = 0.0; stunned is null && waited < 6.0; waited += Step)
        {
            match.Advance(Step);
            if (Buff(match.Foe, "ViktorGravitonFieldStun") is not null) stunned = match.Now;
        }
        TestAssert.True(stunned is not null, "the foe is stunned within six seconds in the field; buffs: " + Names(match.Foe));
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    // Augment: Power (3196). Its tooltip says three seconds; ViktorAugmentQ.luaobj adds Haste for two, and so did Riot's server: 901 of 901 Hastes
    // his Power Transfer gave him in 1.0.0.131 replays last 2.0. The replicated speed there goes from 380 to 477 (380 x 1.3 under the soft caps).
    [Check("scripting.p132-viktor-power-augment-hastes-for-two-seconds")]
    public static void PowerAugmentHastesForTwoSeconds()
    {
        foreach (var (item, speed) in new[] { (3196, 477.0), (3200, 380.0) })
        {
            using var match = new Match("Viktor", foeChampion: "Orianna");
            match.Runtime.Waves!.AutomaticSpawningEnabled = false;
            match.Learn(1);
            match.Hero.Inventory = [new InventorySlot(item), new InventorySlot(3158), null, null, null, null];
            match.Runtime.HeroStats.Refresh(match.Hero, push: false);
            match.Advance(0.5);
            match.Refill();
            TestAssert.Near(380.0, match.Hero.Speed, 1e-6, "fixture: 310 and Ionian Boots of Lucidity");
            TestAssert.True(match.Cast(0, match.Foe), "Q is cast on the foe");
            match.Advance(1.9);
            NearF32(speed, match.Hero.Speed, $"his speed 1.9 seconds after Q with item {item}");
            match.Advance(0.3);
            TestAssert.Near(380.0, match.Hero.Speed, 1e-6, $"and 2.2 seconds after it with item {item}");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
        }
    }

    // Augment: Gravity (3197): the field is cast from 900 instead of 625 (Riot's 758 casts in 1.0.0.131 replays end at 900), and still after a death.
    [Check("scripting.p132-viktor-gravity-augment-reaches-900-also-after-a-death")]
    public static void GravityAugmentReaches900AlsoAfterADeath()
    {
        using var match = new Match("Viktor", foeChampion: "Orianna");
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        match.Learn(1);
        match.Hero.Inventory = [new InventorySlot(3197), null, null, null, null, null];
        match.Runtime.HeroStats.Refresh(match.Hero, push: false);
        match.Advance(0.5);
        for (var life = 0; life < 2; life++)
        {
            TestAssert.Equal("ViktorGravitonFieldAugment", match.Module.SpellName(match.Hero, 1), "the slot holds the augmented field");
            TestAssert.Near(-0.1, match.Hero.CooldownMod, 1e-6, "ten percent cooldown reduction");
            match.Hero.Position = new Position2(7000, 7000);
            match.Foe.Position = new Position2(7890, 7000);
            match.Hero.Waypoints.Clear();
            match.Refill();
            match.Advance(0.1);
            TestAssert.True(match.Cast(1, at: match.Foe.Position), "W is cast at 890");
            match.Advance(1.0);
            TestAssert.True(Buff(match.Foe, "ViktorGravitonFieldDebuff") is not null, "the foe is slowed: " + Names(match.Foe));
            TestAssert.True(match.Hero.Position.X < 7005, "without a step towards it");
            if (life > 0) break;
            match.Runtime.Combat.Kill(match.Hero, match.Foe.NetId);
            match.Runtime.Combat.ScheduleRespawn(match.Hero);
            for (var waited = 0.0; waited < 60.0 && !match.Hero.Alive; waited += Step) match.Advance(Step);
            TestAssert.True(match.Hero.Alive, "fixture: Viktor is back");
            match.Advance(4.0);
        }
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }
}

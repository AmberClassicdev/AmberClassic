using Amberline.Data;
using Amberline.Scripting.BuildingBlocks;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Old champions A to I run their 1.0.0.132 scripts with the 1.0.0.133-1.0.0.150 changes: table and literal rows
/// (BbScriptOverrides.Line150.AtoI.cs) and patches (150/scripts/Patches). These checks read the scripts as the server loads them.
/// </summary>
public static class OldChampionsAtoIChecks
{
    private static BbScript Load(string name)
    {
        var load = BbScriptLoader.Load(GameDataPaths.Default, $"Spells/{name}.luaobj");
        TestAssert.True(load.IsClean, $"{name} loads cleanly");
        return load.Script!;
    }

    private static double[] Table(BbBlock block, string key) =>
        ((BbValue.Table)block.Param(key)!).Items.Select(item => ((BbValue.Number)item).Value).ToArray();

    private static BbBlock Set(BbScript script, string destVar) =>
        script.Walk().Select(entry => entry.Block).Single(block => block.Function == "BBSetVarInTable" && block.Text("DestVar") == destVar &&
                                                                    block.Param("SrcValueByLevel") is not null);

    [Check("authored150.old-champions-a-to-i-tables-carry-the-150-values")]
    public static void TablesCarryThe150Values()
    {
        TestAssert.Equal([110.0, 95.0, 80.0, 0.0, 0.0], Table(Set(Load("AhriTumble"), "NewCd"), "SrcValueByLevel"), "Spirit Rush cooldown (1.0.0.134)");
        TestAssert.Equal([55.0, 110.0, 165.0, 220.0, 275.0], Table(Set(Load("Headbutt"), "Damage"), "SrcValueByLevel"), "Headbutt (1.0.0.144)");
        TestAssert.Equal([0.3, 0.4, 0.5, 0.6, 0.7], Table(Set(Load("GravesMove"), "AttackSpeedMod"), "SrcValueByLevel"), "Quickdraw (1.0.0.146)");
        TestAssert.Equal([5.0, 7.0, 9.0, 11.0, 13.0], Table(Set(Load("IreliaHitenStyle"), "HealthRestoration"), "SrcValueByLevel"),
            "Hiten Style passive heal (1.0.0.136)");
        TestAssert.Equal([10.0, 14.0, 18.0, 22.0, 26.0], Table(Set(Load("IreliaHitenStyleCharged"), "HealthRestoration"), "SrcValueByLevel"),
            "Hiten Style active heal stays doubled (1.0.0.136)");
        TestAssert.Equal([0.9, 0.85, 0.8, 0.75, 0.7], Table(Set(Load("BurningAgony"), "DurationMod"), "SrcValueByLevel"),
            "Burning Agony crowd control reduction 10-30% (1.0.0.139)");
        var grab = Load("RocketGrabMissile").Walk().Select(entry => entry.Block).Where(block => block.Function == "BBApplyDamage").ToList();
        TestAssert.True(grab.All(block => Table(block, "DamageByLevel").SequenceEqual([80.0, 135.0, 190.0, 245.0, 300.0])), "Rocket Grab 80-300 (1.0.0.136)");
        TestAssert.True(grab.All(block => block.Number("SpellDamageRatio") == 1.0), "Rocket Grab ratio 1.0 (1.0.0.136)");
        var pyromania = Load("Pyromania").Walk().Select(entry => entry.Block).First(block => block.Function == "BBIf");
        TestAssert.Equal(4.0, pyromania.Number("Value2"), "Pyromania stuns at four charges (1.0.0.138)");
    }

    [Check("authored150.old-champions-a-to-i-patches-apply")]
    public static void PatchesApply()
    {
        // Ace in the Hole channels 1 s (1.0.0.142): the patched global, as the cast reads it.
        TestAssert.Near(1.0, GameData.Default.SpellChannelDuration("CaitlynAceintheHole"), 1e-9, "Ace in the Hole channels 1 s");

        // Body Slam dashes at 900 at every rank (1.0.0.146; Riot's 151 traffic), not the 132 table nor the 150 data's Effect3 (850-1050).
        var slam = Load("GragasBodySlam").Walk().Select(entry => entry.Block).Single(block => block.Text("DestVar") == "DashSpeed" &&
                                                                                          block.Function != "BBRequireVar");
        TestAssert.Equal("BBSetVarInTable", slam.Function, "Body Slam's speed is a fixed number");
        TestAssert.Equal(900.0, slam.Number("SrcValue"));

        // A stun-spending spell builds no Pyromania stack (1.0.0.138): each stack add sits under Count < 1.
        foreach (var name in new[] { "Disintegrate", "Incinerate", "InfernalGuardian" })
        {
            var guard = Load(name).Walk().Select(entry => entry.Block).Single(block => block.Function == "BBIf" &&
                block.SubBlocks.Any(sub => sub.Function == "BBSpellBuffAdd" && sub.Text("BuffName") == "Pyromania"));
            TestAssert.Equal("Count", guard.Text("Src1Var"), $"{name}: the stack is added only when no stun was spent");
            TestAssert.Equal(1.0, guard.Number("Value2"));
        }

        // Dark Wind deals half again to any unit but a champion (1.0.0.140), base and ability power parts alike.
        foreach (var name in new[] { "FiddlesticksDarkWind", "FiddleSticksDarkWindMissile" })
        {
            var hits = Load(name).Walk().Select(entry => entry.Block).Where(block => block.Function == "BBApplyDamage").ToList();
            TestAssert.Equal(2, hits.Count, $"{name}: a champion hit and an other-unit hit");
            TestAssert.Equal([1.0, 1.5], hits.Select(hit => hit.Number("PercentOfAttack")!.Value).ToArray(), $"{name}: 50% more to minions");
            TestAssert.Equal([0.45, 0.675], hits.Select(hit => hit.Number("SpellDamageRatio")!.Value).ToArray(), $"{name}: the ratio too");
        }
    }

    [Check("authored150.old-champions-a-to-i-behaviour-patches-are-in-the-scripts")]
    public static void BehaviourPatchesAreInTheScripts()
    {
        static List<BbBlock> All(string name) => Load(name).Walk().Select(entry => entry.Block).ToList();

        // Pyroclasm (1.0.0.144): every bounce is slot 1, and from an ablaze target a champions-only loop runs first.
        foreach (var name in new[] { "BrandWildfire", "BrandWildfireMissile" })
        {
            var blocks = All(name);
            TestAssert.False(blocks.Any(block => block.Function == "BBSpellCast" && block.Number("SlotNumber") == 4), $"{name}: no slot 4 bounce");
            var loops = blocks.Where(block => block.Function == "BBForEachUnitInTargetAreaRandom").ToList();
            TestAssert.Equal(2, loops.Count, $"{name}: the champions loop and the shipped loop");
            TestAssert.Equal("AffectEnemies AffectHeroes ", loops[0].Text("Flags"), $"{name}: champions first");
        }

        // Essence Flux (1.0.0.150): no enemy attack speed debuff.
        TestAssert.False(All("EzrealEssenceFluxMissile").Any(block => block.Function == "BBSpellBuffAdd" && block.Text("BuffName") == "EzrealEssenceFluxMissile"),
            "Essence Flux adds no debuff");
        // Remove Scurvy (1.0.0.145): blinds too.
        TestAssert.True(All("RemoveScurvy").Any(block => block.Function == "BBSpellBuffRemoveType" && block.Param("Type") is BbValue.Reference { Name: "BUFF_Blind" }),
            "Remove Scurvy removes blinds");
        // Parrrley (1.0.0.143): mana back on a kill.
        TestAssert.True(All("Parley").Any(block => block.Function == "BBIncPAR" && block.Text("DeltaVar") == "Refund"), "Parrrley refunds mana on a kill");
        // Hextech Shrapnel Shells (1.0.0.146): from total attack damage, not the (critical) hit.
        TestAssert.True(All("RapidReload").Any(block => block.Function == "BBMath" && block.Text("DestVar") == "TrueDamageAmount" &&
            block.Text("Src2Var") == "AttackTotal"), "the passive reads total attack damage");
        // Rupture (1.0.0.144) waits 0.625 s.
        TestAssert.True(All("Rupture").Any(block => block.Function == "BBSpellBuffAdd" && block.Number("Duration") == 0.625), "Rupture's delay");
    }
}

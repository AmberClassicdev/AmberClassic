using Amberline.Scripting.BuildingBlocks;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. The 1.0.0.133-1.0.0.150 patch notes on the 1.0.0.132 scripts of the Summoner's Rift monsters (150/scripts/Patches): the Dragon's
/// burn no longer breaks Recall (V1.0.0.150), Crest of the Ancient Golem's 0.5% (V1.0.0.136), the small camps' sigil mana (V1.0.0.135 and
/// V1.0.0.138) and Baron Nashor's hit on his 1.0.0.150 record (V1.0.0.134).
/// </summary>
public static class MonsterPatchChecks
{
    private static IEnumerable<(string Hook, BbBlock Block)> Blocks(string script) => Script(script).Walk();

    private static string? Constant(BbBlock block, string key) => block.Param(key) switch
    {
        BbValue.Reference reference => reference.Name,
        BbValue.Text text => text.Value,
        _ => null,
    };

    [Check("authored150.dragon-burning-ticks-as-periodic-damage-so-recall-goes-on")]
    public static void DragonBurningIsPeriodic()
    {
        var damage = Blocks("DragonBurning").Where(item => item.Block.Function == "BBApplyDamage").Select(item => item.Block).ToList();
        TestAssert.Equal(1, damage.Count, "DragonBurning deals one damage");
        TestAssert.Equal("DAMAGESOURCE_PERIODIC", Constant(damage[0], "SourceDamageType"), "the burn is a periodic damage (132: PROC)");
        // Recall ends its channel on any damage whose source is not periodic: the burn passes through.
        foreach (var recall in new[] { "Recall", "RecallImproved", "OdinRecall", "OdinRecallImproved" })
            TestAssert.True(Blocks(recall).Any(item => item.Hook == "BuffOnTakeDamage" &&
                                                     Constant(item.Block, "Value1") == "DAMAGESOURCE_PERIODIC"),
                $"{recall} lets periodic damage through");
    }

    [Check("authored150.crest-of-the-ancient-golem-gives-half-a-percent-of-maximum-mana-and-energy")]
    public static void CrestIsHalfAPercent()
    {
        var multipliers = Blocks("CrestoftheAncientGolem")
            .Where(item => item.Block.Function == "BBMath" && item.Block.Text("DestVar") is "ManaRegen" or "EnergyRegen")
            .Select(item => item.Block.Number("Src2Value")).ToList();
        TestAssert.Equal(2, multipliers.Count, "the mana and the energy share");
        TestAssert.True(multipliers.All(value => value == 0.005), "0.5% of the maximum (V1.0.0.136; 132: 1%)");
    }

    [Check("authored150.small-camp-sigil-restores-up-to-forty-mana")]
    public static void SigilRestoresMana()
    {
        var execute = Blocks("MonsterRegenSpell").Where(item => item.Hook == "TargetExecute").Select(item => item.Block).ToList();
        TestAssert.True(execute.Any(block => block.Function == "BBIncHealth"), "the 132 health part stays");
        TestAssert.True(execute.Any(block => block.Function == "BBMath" && block.Text("DestVar") == "manaToRestore" && block.Number("Src1Value") == 40),
            "40 x the missing mana fraction (V1.0.0.138)");
        TestAssert.True(execute.Any(block => block.Function == "BBIncPAR" && block.Text("DeltaVar") == "manaToRestore" &&
                                             Constant(block, "PARType") == "PAR_MANA"), "the mana goes to the killer's mana pool");
    }

    [Check("authored150.baron-attack-deals-the-whole-150-record-damage")]
    public static void BaronHitIsTheRecord()
    {
        var hit = Blocks("WormAttack").Where(item => item.Hook == "TargetExecute" && item.Block.Function == "BBApplyDamage")
            .Select(item => item.Block).Single();
        TestAssert.Equal(1.0, hit.Number("PercentOfAttack"), "PercentOfAttack 1 (132: 0.7 of 600)");
        TestAssert.Equal(460.0, Amberline.Data.GameData.Default.Champion("Worm").BaseDamage, "the 1.0.0.150 record: 460");
    }
}

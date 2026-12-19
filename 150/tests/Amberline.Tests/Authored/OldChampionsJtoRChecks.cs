using Amberline.Scripting.BuildingBlocks;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Old champions J to R on 1.0.0.150: the rows of BbScriptOverrides.Line150.JtoR.cs that put their 1.0.0.132 scripts to the
/// 1.0.0.133-1.0.0.150 changes (each champion's patch history on the League of Legends wiki). Behaviour checks stay in each champion's file.
/// </summary>
public static class OldChampionsJtoRChecks
{
    private static readonly string[] JtoRScripts =
    [
        "JaxEmpowerTwo", "JaxRelentlessAssault", "JaxRelentlessAssaultSpeed",
        "HowlingGaleSpell", "HowlingGaleSpell1", "HowlingGaleSpell3", "SowTheWind", "ReapTheWhirlwind",
        "RiftWalk", "JudicatorDivineBlessing", "JudicatorRighteousFuryAttack",
        "BlindMonkWTwo", "BlindMonkWManager", "BlindMonkQTwoDash", "BlindMonkPassive", "Highlander",
        "MissFortuneRShotExtra", "MissFortuneScatterAoE", "MissFortuneStrut", "MissFortuneStrutDebuff",
        "NocturneUmbraBlades", "NocturneUmbraBladesAttack", "NocturneShroudofDarkness",
        "Consume", "IceBlast", "Visionary_Counter", "OlafRagnarok",
        "LeonaShieldOfDaybreak", "KogMawVoidOozeMissile", "KogMawLivingArtillery", "WallOfPain", "Landslide", "UFSlash", "SoulShackles", "EmpathizeAura", "LuxLightstrikeKugel",
    ];

    private static bool HoldsNumbers(BbValue? value, double[] numbers) => value switch
    {
        BbValue.Table table => table.Items.Count == numbers.Length &&
                               table.Items.Select((item, i) => item is BbValue.Number n && Math.Abs(n.Value - numbers[i]) < 1e-9).All(x => x),
        BbValue.Number number => numbers.Length == 1 && Math.Abs(number.Value - numbers[0]) < 1e-9,
        _ => false,
    };

    /// <summary>Each J-R row finds its table or literal in the loaded script: the 150 value is there and the 132 one is gone.</summary>
    [Check("authored150.old-champions-j-to-r-rows-replace-the-132-numbers")]
    public static void RowsReplaceThe132Numbers()
    {
        var rows = BbScriptOverrides.Rows.Where(row => JtoRScripts.Contains(row.Script)).ToList();
        TestAssert.True(rows.Count > 0, "the J-R rows");
        TestAssert.Equal(JtoRScripts.Length, rows.Select(row => row.Script).Distinct().Count(), "every listed script has a row");
        foreach (var row in rows)
        {
            var blocks = Script(row.Script).Walk().Select(item => item.Block)
                .Where(block => row.DestVar is null || block.Text("DestVar") == row.DestVar).ToList();
            TestAssert.True(blocks.Any(block => HoldsNumbers(block.Param(row.Table), row.Wiki)),
                $"{row.Script} {row.Table} {row.DestVar} holds {string.Join("/", row.Wiki)}");
            TestAssert.False(blocks.Any(block => HoldsNumbers(block.Param(row.Table), row.Shipped)),
                $"{row.Script} {row.Table} {row.DestVar} no longer holds {string.Join("/", row.Shipped)}");
        }
    }
}

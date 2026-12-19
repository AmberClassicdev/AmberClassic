namespace Amberline.Scripting.BuildingBlocks;

/// <summary>
/// NOT RETAIL, port 150: 1.0.0.133-1.0.0.150 values for the 1.0.0.132 scripts of the old champions S to Z (see BbScriptOverridesLine).
/// Every row quotes the patch note that changes the number (the champion's patch history on the League of Legends wiki,
/// wiki.leagueoflegends.com/en-us/&lt;Champion&gt;/Patch_history, checked 19 December 2026). A change the rows cannot express (a ratio on bonus
/// attack damage instead of total, an effect taken away) is a patch file in 150/scripts/Patches.
/// </summary>
internal static partial class BbScriptOverridesLine
{
    private static BbScriptOverrides.Row[] ChampionsStoZ =>
    [
        // Shaco. TwoShivPoison: BBApplyDamage DamageByLevel and the 0.5 of total attack damage (Patches/TwoShivPoison.lua reads bonus AD).
        new("TwoShivPoison", "DamageByLevel", null, [40, 80, 120, 160, 200], [50, 90, 130, 170, 210],
            "Shaco/Patch_history V1.0.0.136: \"Base damage increased to 50 / 90 / 130 / 170 / 210 from 40 / 80 / 120 / 160 / 200.\""),
        new("TwoShivPoison", "Src2Value", "AttackDamageMod", [0.5], [1.0],
            "Shaco/Patch_history V1.0.0.136: \"AD ratio changed to (+ 100% bonus AD) from (+ 50% AD)\""),
    ];
}

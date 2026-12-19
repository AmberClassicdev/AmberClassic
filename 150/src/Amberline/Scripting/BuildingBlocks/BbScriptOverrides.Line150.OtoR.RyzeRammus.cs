namespace Amberline.Scripting.BuildingBlocks;

/// <summary>
/// NOT RETAIL, port 150: 1.0.0.133-1.0.0.150 values for the 1.0.0.132 scripts of Ryze and Rammus (see BbScriptOverrides.Line150.OtoR.cs).
/// Every row quotes the patch note that changes the number (the champion's patch history on the League of Legends wiki,
/// wiki.leagueoflegends.com/en-us/&lt;Champion&gt;/Patch_history, checked 19 December 2026); the 1.0.0.150 spell data (inibin) and tooltip
/// carry the same numbers. What a row cannot express is a patch file in 150/scripts/Patches (Spell Flux's mana ratio, Desperate Power).
/// </summary>
internal static partial class BbScriptOverridesLine
{
    private static BbScriptOverrides.Row[] ChampionsRyzeRammus =>
    [
        // Ryze. Overload (the 1.0.0.150 inibin: Effect1 60-160, Effect3 6.5, Coefficient 0.4).
        new("Overload", "SrcValueByLevel", "BaseDamage", [40, 65, 90, 115, 140], [60, 85, 110, 135, 160],
            "Ryze/Patch_history V1.0.0.139, Overload: \"Base damage increased to 60 / 85 / 110 / 135 / 160 from 40 / 65 / 90 / 115 / 140.\""),
        new("Overload", "Src2Value", "BonusDamage", [0.08], [0.065],
            "Ryze/Patch_history V1.0.0.134, Overload: \"Mana ratio reduced to 7.5% from 8%\"; V1.0.0.139: \"Mana ratio reduced to 6.5% from 7.5%\""),
        new("Overload", "SpellDamageRatio", null, [0.2], [0.4],
            "Ryze/Patch_history V1.0.0.139, Overload: \"AP ratio increased to 40% AP from 20% AP.\""),
        new("Overload", "SpellDamageRatio", null, [0.1], [0.2],
            "Ryze/Patch_history V1.0.0.139, Overload: AP ratio 40% from 20%; the Desperate Power splash is half of the hit (1.0.0.150 tooltip: \"Spells deal 50% area of effect damage\")."),
        // Rune Prison (the 1.0.0.150 inibin: Effect1 0.75-1.75, Effect3 4.5).
        new("RunePrison", "DurationByLevel", null, [1, 1.25, 1.5, 1.75, 2], [0.75, 1, 1.25, 1.5, 1.75],
            "Ryze/Patch_history V1.0.0.139, Rune Prison: \"Duration reduced to 0.75 / 1 / 1.25 / 1.5 / 1.75 seconds from 1 / 1.25 / 1.5 / 1.75 / 2.\""),
        new("RunePrison", "Src2Value", "ManaDamage", [0.05], [0.045],
            "Ryze/Patch_history V1.0.0.139, Rune Prison: \"Mana ratio reduced to 4.5% from 5%.\""),
        // The tooltips' @f1@ (Overload and Rune Prison: Effect3 percent of the maximum mana; Spell Flux's is Patches/CharScriptRyze.lua).
        new("CharScriptRyze", "Src2Value", "BonusDamage", [0.08], [0.065],
            "Ryze/Patch_history V1.0.0.139, Overload: \"Mana ratio reduced to 6.5% from 7.5%\" (the tooltip's mana part)"),
        new("CharScriptRyze", "Src2Value", "BonusDamage2", [0.05], [0.045],
            "Ryze/Patch_history V1.0.0.139, Rune Prison: \"Mana ratio reduced to 4.5% from 5%.\" (the tooltip's mana part)"),

        // Rammus. Defensive Ball Curl (the 1.0.0.150 inibin: Effect1 40-120); CharScriptRammus adds the same bonus (rank one's before the
        // spell is learned) to the armor of the tooltip's @f1@.
        new("DefensiveBallCurl", "SrcValueByLevel", "ArmorAmount", [50, 75, 100, 125, 150], [40, 60, 80, 100, 120],
            "Rammus/Patch_history V1.0.0.134, Defensive Ball Curl: \"Bonus resistances reduced to 40 / 60 / 80 / 100 / 120 from 50 / 75 / 100 / 125 / 150.\""),
        new("CharScriptRammus", "SrcValueByLevel", "Level", [50, 75, 100, 125, 150], [40, 60, 80, 100, 120],
            "Rammus/Patch_history V1.0.0.134, Defensive Ball Curl: \"Bonus resistances reduced to 40 / 60 / 80 / 100 / 120 from 50 / 75 / 100 / 125 / 150.\" (the tooltip's armor)"),
        new("CharScriptRammus", "Src2Value", "bonusArmor", [50], [40],
            "Rammus/Patch_history V1.0.0.134, Defensive Ball Curl: bonus resistances 40 at rank one from 50 (the tooltip's armor before the spell is learned)"),
    ];
}

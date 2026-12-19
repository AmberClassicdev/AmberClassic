namespace Amberline.Scripting.BuildingBlocks;

/// <summary>
/// NOT RETAIL, port 150: 1.0.0.133-1.0.0.150 values for the 1.0.0.132 scripts of Orianna (see BbScriptOverrides.Line150.OtoR.cs).
/// Every row quotes the patch note that changes the number (Orianna's patch history on the League of Legends wiki,
/// wiki.leagueoflegends.com/en-us/Orianna/Patch_history, and the 1.0.0.142 and 1.0.0.143 notes, checked 19 December 2026). The ball's longer
/// leash on an allied champion and the passive's tooltip ratio are patch files (150/scripts/Patches/OrianaGhost.lua, OrianaSpellSword.lua).
/// </summary>
internal static partial class BbScriptOverridesLine
{
    private static BbScriptOverrides.Row[] ChampionsOrianna =>
    [
        // Clockwork Windup (OrianaSpellSword: the tooltip numbers in BuffOnUpdateActions and the damage in BuffOnHitUnit read the same rows).
        // The base damage by level is the one of Orianna's wiki page of 14 October 2012: 10 / 18 / 26 / 34 / 42 / 50 at levels 1, 4, 7, 10, 13
        // and 16 (the 132 table runs to level 21; levels 19 to 21 cannot be reached and keep 50).
        new("OrianaSpellSword", "SrcValueByLevel", "BaseDamage",
            [5, 5, 5, 10, 10, 10, 15, 15, 15, 20, 20, 20, 25, 25, 25, 30, 30, 30, 35, 35, 35],
            [10, 10, 10, 18, 18, 18, 26, 26, 26, 34, 34, 34, 42, 42, 42, 50, 50, 50, 50, 50, 50],
            "Orianna/Patch_history V1.0.0.142: Clockwork Windup \"Base damage adjusted to 10-50 from 5-30.\" (by level: wiki of 14 October 2012)"),
        new("OrianaSpellSword", "Src2Value", "Damage", [0.2], [0.15],
            "Orianna/Patch_history V1.0.0.142: Clockwork Windup \"Ability power ratio reduced to 0.15 from 0.2.\""),
        new("OrianaSpellSword", "Src1Value", "Multiplier", [0.15], [0.2],
            "Orianna/Patch_history V1.0.0.142: Clockwork Windup \"Damage amplification per stack increased to 20% from 15%.\""),
        // OrianaPowerDagger on the target and OrianaPowerDaggerDisplay on Orianna (the two BBSpellBuffAdd blocks of BuffOnHitUnit).
        new("OrianaSpellSword", "MaxStack", null, [3], [2],
            "Orianna/Patch_history V1.0.0.142: Clockwork Windup \"Maximum stacks reduced to 2 from 3.\""),

        // Command: Attack. OrianaIzunaCommand deals it when the ball already sits at the target point (no missile), OrianaIzuna on the units
        // the missile passes through and at its end. The 150 inibin's effect 1 and coefficient are already 60-180 and 0.5.
        new("OrianaIzunaCommand", "SrcValueByLevel", "BaseDamage", [60, 100, 140, 180, 220], [60, 90, 120, 150, 180],
            "Orianna/Patch_history V1.0.0.142: Command: Attack \"Base damage reduced to 60 / 90 / 120 / 150 / 180 from 60 / 100 / 140 / 180 / 220.\""),
        new("OrianaIzunaCommand", "Src2Value", "BonusDamage", [0.6], [0.5],
            "Orianna/Patch_history V1.0.0.142 (\"Ability power ratio reduced to 0.4 from 0.6.\") then V1.0.0.143 (\"ability power ratio increased to 0.5 from 0.4\")"),
        new("OrianaIzuna", "SrcValueByLevel", "BaseDamage", [60, 100, 140, 180, 220], [60, 90, 120, 150, 180],
            "Orianna/Patch_history V1.0.0.142: Command: Attack \"Base damage reduced to 60 / 90 / 120 / 150 / 180 from 60 / 100 / 140 / 180 / 220.\""),
        new("OrianaIzuna", "Src2Value", "BonusDamage", [0.6], [0.5],
            "Orianna/Patch_history V1.0.0.142 (\"Ability power ratio reduced to 0.4 from 0.6.\") then V1.0.0.143 (\"ability power ratio increased to 0.5 from 0.4\")"),

        // Command: Dissonance.
        new("OrianaDissonanceCommand", "Src2Value", "BonusDamage", [0.5], [0.7],
            "Orianna/Patch_history V1.0.0.142: Command: Dissonance \"ability power ratio increased to 0.7 from 0.5.\""),

        // The shared spell cooldown: OrianaGlobalCooldown puts every learned spell whose cooldown is shorter on it (BBIf Value2, then
        // BBSetSlotSpellCooldownTimeVer2 Src). The 1.0.0.132 script holds 0.24 where the note's old value is 0.5; the new value is the note's.
        new("OrianaGlobalCooldown", "Value2", null, [0.24], [0.15],
            "Orianna/Patch_history V1.0.0.142: \"Global spell cooldown reduced to 0.15 from 0.5.\""),
        new("OrianaGlobalCooldown", "Src", null, [0.24], [0.15],
            "Orianna/Patch_history V1.0.0.142: \"Global spell cooldown reduced to 0.15 from 0.5.\""),
    ];
}

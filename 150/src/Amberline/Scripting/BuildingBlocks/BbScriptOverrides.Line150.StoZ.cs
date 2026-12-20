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

        // Sivir. Boomerang Blade (SpiralBlade fires SpiralBladeMissile); its 1.1 bonus AD ratio went to 1.0 in 1.0.0.133 and back to 1.1 in 1.0.0.139.
        new("SpiralBladeMissile", "DamageByLevel", null, [70, 115, 160, 205, 250], [60, 105, 150, 195, 240],
            "Sivir/Patch_history V1.0.0.133: \"Base damage reduced to 60 / 105 / 150 / 195 / 240 from 70 / 115 / 160 / 205 / 250.\""),
        new("OnTheHunt", "SrcValueByLevel", "MoveSpeedMod", [0.25, 0.25, 0.25], [0.2, 0.2, 0.2],
            "Sivir/Patch_history V1.0.0.133: \"Bonus movement speed reduced to 20% from 25.\""),
        new("OnTheHunt", "DurationByLevel", null, [15, 15, 15], [10, 10, 10],
            "Sivir/Patch_history V1.0.0.133: \"Duration reduced to 10 seconds from 15.\""),

        // Soraka.
        new("AstralBlessing", "SrcValueByLevel", "AstralArmor", [25, 50, 75, 100, 125], [25, 45, 65, 85, 105],
            "Soraka/Patch_history V1.0.0.139: \"Armor bonus reduced at later ranks to 25 / 45 / 65 / 85 / 105 from 25 / 50 / 75 / 100 / 125.\""),
        new("AstralBlessing", "Duration", null, [5], [3],
            "Soraka/Patch_history V1.0.0.142: \"Armor buff duration reduced to 3 seconds from 5.\""),
        new("Infuse", "DeltaByLevel", null, [25, 50, 75, 100, 125], [40, 80, 120, 160, 200],
            "Soraka/Patch_history V1.0.0.134: \"Ally mana restore increased to 40 / 80 / 120 / 160 / 200 mana from 25 / 50 / 75 / 100 / 125.\""),
        new("Infuse", "SpellDamageRatio", null, [0.75], [0.6],
            "Soraka/Patch_history V1.0.0.151: \"Tooltip now states the correct ability power ratio at 0.6.\" The 1.0.0.150 tooltip shows the record's " +
            "Coefficient 0.75 (@CharAbilityPower@), so the damage the 151 note calls correct, 0.6, is the one 150 dealt (the 132 script has 0.75; " +
            "the change from 0.75 is not in the 133-150 notes). Choice made on that reading (owner rule of 19/12: decide minor points and say so)."),
        new("StarcallDamage", "Duration", null, [8], [5],
            "Soraka/Patch_history V1.0.0.139: \"Duration of magic resist reduction decreased to 5 seconds from 8.\""),

        // Shen. Feint and Stand United (the rest of Shen is in 150/scripts: Ki Strike, Vorpal Blade and their buffs written for 150, Patches/ShenShadowDash.lua).
        new("ShenFeint", "SrcValueByLevel", "baseDamageBlock", [50, 100, 150, 200, 250], [70, 115, 160, 205, 250],
            "Shen/Patch_history February 21, 2012 hotfix (after V1.0.0.134): \"Shield reduced to 70 / 115 / 160 / 205 / 250 from 70 / 120 / 170 / 220 / 270.\""),
        new("ShenFeint", "Src2Value", "BonusHealth", [0.75], [0.6],
            "Shen/Patch_history V1.0.0.134: \"AP ratio reduced to (+60% AP) from (+75% AP)\""),
        new("ShenFeint", "DurationByLevel", null, [2.5, 2.5, 2.5, 2.5, 2.5], [3, 3, 3, 3, 3],
            "Shen/Patch_history V1.0.0.134: \"Duration increased to 3 seconds from 2.5\""),
        new("ShenStandUnited", "SrcValueByLevel", "baseShieldHealth", [200, 475, 750], [250, 550, 850],
            "Shen/Patch_history V1.0.0.134: \"Shield increased to 250 / 550 / 850 from 200 / 475 / 750.\""),
        new("ShenStandUnited", "Src1Value", "bonusShieldHealth", [1.5], [1.35],
            "Shen/Patch_history V1.0.0.134: \"AP ratio reduced to (+135% AP) from (+150% AP) (undocumented).\""),
        new("ShenStandUnited", "Duration", null, [7.5], [5],
            "Shen/Patch_history V1.0.0.134: \"Shield duration reduced to 5 seconds from 7.5.\""),
        new("ShenStandUnited", "Duration", null, [2.5], [3],
            "Shen/Patch_history V1.0.0.134: \"Channel time increased to 3 seconds from 2.5.\" (ShenStandUnitedTarget lasts the channel; Patches/ShenStandUnited.lua sets ChannelDuration)"),

        // Shyvana. Dragon's Descent passive; the dragon form's table is twice the human one ("Defensive bonuses are doubled in Dragon Form", 150 tooltip).
        new("ShyvanaDragonScales", "SrcValueByLevel", "DefenseToAdd", [15, 20, 25], [10, 15, 20],
            "Shyvana/Patch_history V1.0.0.136: \"Passive bonus resistances reduced to 10 / 15 / 20 from 15 / 20 / 25.\""),
        new("ShyvanaDragonScales", "SrcValueByLevel", "DefenseToAdd", [30, 40, 50], [20, 30, 40],
            "Shyvana/Patch_history V1.0.0.136 (passive 10 / 15 / 20 from 15 / 20 / 25), doubled in Dragon Form as the 1.0.0.150 tooltip says."),

        // Swain. Ravenous Flock: upkeep per second and the cooldown the script sets when the form ends (10 x (1 + cooldown reduction)).
        new("SwainMetamorphism", "SrcValueByLevel", "ManaCostInc", [5, 7, 9], [5, 6, 7],
            "Swain/Patch_history V1.0.0.138: \"Upkeep cost reduced to 5 / 6 / 7 mana from 5 / 7 / 9.\""),
        new("SwainMetamorphism", "Src1Value", "NewCooldown", [10], [8],
            "Swain/Patch_history V1.0.0.141: \"Cooldown reduced to 8 seconds from 10.\""),

        // Teemo. Noxious Trap arms (stealth and armor) once its LifeTime reaches the literal; Toxic Shot's impact is a multiple of the tick
        // (Patches/ToxicShotParticle.lua sets the ratios of the same note).
        new("BantamTrap", "Value2", null, [2], [1],
            "Teemo/Patch_history V1.0.0.135: Noxious Trap arming time reduced to 1 second from 2."),
        new("ToxicShotParticle", "Src2Value", "DamagePerTickFirst", [1.5], [5.0 / 3.0],
            "Teemo/Patch_history V1.0.0.145: Toxic Shot initial damage increased to 10 / 20 / 30 / 40 / 50 from 9 / 18 / 27 / 36 / 45 (the tick is 6 / 12 / 18 / 24 / 30)."),

        // Udyr.
        new("UdyrTurtleStance", "SrcValueByLevel", "ShieldAmount", [60, 100, 140, 180, 220], [60, 95, 130, 165, 200],
            "Udyr/Patch_history V1.0.0.139: \"Shield health reduced to 60 / 95 / 130 / 165 / 200 from 60 / 100 / 140 / 180 / 220.\""),

        // Urgot. Acid Hunter changed in 1.0.0.143 and went back in 1.0.0.144 to the 1.0.0.132 values, so it keeps its script.
        new("UrgotTerrorCapacitorActive2", "SrcValueByLevel", "ShieldAmount", [80, 140, 200, 260, 320], [80, 130, 180, 230, 280],
            "Urgot/Patch_history V1.0.0.140b: Terror Capacitor shield health reduced to 80 / 130 / 180 / 230 / 280 from 80 / 140 / 200 / 260 / 320."),
        new("UrgotSwap2", "SrcValueByLevel", "DefInc", [80, 105, 130], [60, 90, 120],
            "Urgot/Patch_history V1.0.0.140b: Hyper-Kinetic Position Reverser armor and magic resist bonus reduced to 60 / 90 / 120 from 80 / 105 / 130."),

        // Vladimir.
        new("VladimirTidesofBloodNuke", "SrcValueByLevel", "BaseDamage", [60, 90, 120, 150, 180], [60, 85, 110, 135, 160],
            "Vladimir/Patch_history V1.0.0.147b: Tides of Blood base damage reduced to 60 / 85 / 110 / 135 / 160 from 60 / 90 / 120 / 150 / 180."),
        new("VladimirHemoplagueMissile", "SrcValueByLevel", "DamageIncrease", [-0.14, -0.14, -0.14], [-0.12, -0.12, -0.12],
            "Vladimir/Patch_history V1.0.0.134: \"Hemoplague damage amplification reduced to 12% from 14%\" (patch notes 1.0.0.134)."),

        // Warwick. Infinite Duress: base damage and 2.0 of bonus attack damage (Patches/InfiniteDuress.lua reads bonus AD instead of total).
        new("InfiniteDuress", "SrcValueByLevel", "baseDamage", [200, 300, 400], [250, 335, 420],
            "Warwick/Patch_history V1.0.0.134 (patch notes 1.0.0.134): \"Infinite Duress damage changed to 250 / 335 / 420 (+2.0 bonus attack damage) from 200 / 300 / 400\""),
        new("InfiniteDuress", "Src1Value", "bonusDamage", [1.667], [2.0],
            "Warwick/Patch_history V1.0.0.134: +200% bonus AD from +167% total AD."),
        new("HungeringStrike", "SrcValueByLevel", "MaxHealth", [0.08, 0.11, 0.14, 0.17, 0.2], [0.08, 0.1, 0.12, 0.14, 0.16],
            "Warwick/Patch_history V1.0.0.139: Hungering Strike health damage reduced to 8 / 10 / 12 / 14 / 16% of the target's maximum health from 8 / 11 / 14 / 17 / 20."),

        // Xerath. Mage Chains (both forms of the spell, before and after Locus of Power).
        new("XerathMageChains", "SpellDamageRatio", null, [0.7], [0.8],
            "Xerath/Patch_history V1.0.0.142: \"Ability power ratio increased to (+ 80% AP) from (+ 70% AP).\""),
        new("XerathMageChainsExtended", "SpellDamageRatio", null, [0.7], [0.8],
            "Xerath/Patch_history V1.0.0.142: \"Ability power ratio increased to (+ 80% AP) from (+ 70% AP).\""),
        // NOT RETAIL, measured: Riot's 1.0.0.150/151 servers sent Fling's throw (gravity 60, IdealDistance 420) as a fixed 0.370 s flight
        // (median of 21 throws of 244 to 795 units, 0.369-0.372 but one), where the shipped 1000 gives 420 / 1000 = 0.42 s; 420 / 0.3704 = 1134.
        new("Fling", "Speed", null, [1000.0], [1134.0],
            "NOT RETAIL: Riot 1.0.0.150/151 replays (owner, 20 December 2026): Fling's flight lasts 0.370 s, 420 / 1134."),
    ];
}

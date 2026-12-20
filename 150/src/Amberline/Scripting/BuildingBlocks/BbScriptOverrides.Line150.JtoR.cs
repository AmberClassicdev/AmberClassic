namespace Amberline.Scripting.BuildingBlocks;

/// <summary>NOT RETAIL, port 150: 1.0.0.133-1.0.0.150 values for the 1.0.0.132 scripts of the old champions J to R (see BbScriptOverridesLine).</summary>
internal static partial class BbScriptOverridesLine
{
    private static BbScriptOverrides.Row[] ChampionsJtoR =>
    [
        // Jax (patch history on the League of Legends wiki).
        new("JaxEmpowerTwo", "DamageByLevel", null, [40, 85, 130, 175, 220], [40, 75, 110, 145, 180],
            "Jax/Patch_history V1.0.0.140b, Empower: \"Base damage reduced to 40 / 75 / 110 / 145 / 180 from 40 / 85 / 130 / 175 / 220.\""),
        // The script sets the slot's cooldown itself when the empowered attack is spent (OnBuffDeactivate, SpellCooldown).
        new("JaxEmpowerTwo", "SrcValueByLevel", "SpellCooldown", [9, 7.5, 6, 4.5, 3], [7, 6, 5, 4, 3],
            "Jax/Patch_history V1.0.0.133, Empower: the early ranks' cooldowns, higher than intended, fixed (the 150 data and the wiki of October 2012: 7 / 6 / 5 / 4 / 3)."),
        new("JaxRelentlessAssault", "SrcValueByLevel", "Duration", [6, 6, 6], [8, 8, 8],
            "Jax/Patch_history V1.0.0.133, Grandmaster's Might: duration 8 seconds instead of 6."),
        new("JaxRelentlessAssaultSpeed", "SrcValueByLevel", "BonusADAP", [25, 45, 65], [25, 35, 45],
            "Jax/Patch_history V1.0.0.136, Grandmaster's Might: armor and magic resist on activation instead of attack damage and ability power (wiki of October 2012: 25 / 35 / 45 + 30% bonus AD armor, 25 / 35 / 45 + 20% AP magic resist)."),
        // Janna (patch history on the League of Legends wiki).
        // Howling Gale: the charge picks HowlingGaleSpell (up to 1 s), HowlingGaleSpell1 (2 s), HowlingGaleSpell2 (3 s) or HowlingGaleSpell3; each
        // throws the target to a point 100 from it (BBGetRandomPointInAreaUnit Radius and InnerRadius 100). Reconstruction: "80 + 10 per second
        // channeling" read as 80, 90, 100, 110 for the four whirlwinds.
        new("HowlingGaleSpell", "Radius", null, [100], [80], "Janna/Patch_history V1.0.0.138, Howling Gale: knockup distance (80 + 10 per second channeling) from 100."),
        new("HowlingGaleSpell", "InnerRadius", null, [100], [80], "Janna/Patch_history V1.0.0.138, Howling Gale: knockup distance (80 + 10 per second channeling) from 100."),
        new("HowlingGaleSpell1", "Radius", null, [100], [90], "Janna/Patch_history V1.0.0.138, Howling Gale: knockup distance (80 + 10 per second channeling) from 100."),
        new("HowlingGaleSpell1", "InnerRadius", null, [100], [90], "Janna/Patch_history V1.0.0.138, Howling Gale: knockup distance (80 + 10 per second channeling) from 100."),
        new("HowlingGaleSpell3", "Radius", null, [100], [110], "Janna/Patch_history V1.0.0.138, Howling Gale: knockup distance (80 + 10 per second channeling) from 100."),
        new("HowlingGaleSpell3", "InnerRadius", null, [100], [110], "Janna/Patch_history V1.0.0.138, Howling Gale: knockup distance (80 + 10 per second channeling) from 100."),
        // The Move buff goes to the bounce point with IdealDistance 100 (FURTHEST_WITHIN_RANGE): it follows the radius, or the 110 bounce stops at 100.
        new("HowlingGaleSpell", "SrcValue", "IdealDistance", [100], [80], "Janna/Patch_history V1.0.0.138, Howling Gale: knockup distance (80 + 10 per second channeling) from 100."),
        new("HowlingGaleSpell1", "SrcValue", "IdealDistance", [100], [90], "Janna/Patch_history V1.0.0.138, Howling Gale: knockup distance (80 + 10 per second channeling) from 100."),
        new("HowlingGaleSpell3", "SrcValue", "IdealDistance", [100], [110], "Janna/Patch_history V1.0.0.138, Howling Gale: knockup distance (80 + 10 per second channeling) from 100."),
        new("SowTheWind", "SrcValueByLevel", "MovementSpeedMod", [0.08, 0.10, 0.12, 0.14, 0.16], [0.04, 0.07, 0.10, 0.13, 0.16],
            "Janna/Patch_history V1.0.0.142, Zephyr: passive movement speed 4 / 7 / 10 / 13 / 16% from 8 / 10 / 12 / 14 / 16%."),
        new("SowTheWind", "Duration", null, [4], [3], "Janna/Patch_history V1.0.0.142, Zephyr: slow duration 3 seconds from 4."),
        new("SowTheWind", "SpellDamageRatio", null, [0.8], [0.6], "Janna/Patch_history V1.0.0.144, Zephyr: AP ratio (+60% AP) from (+80% AP)."),
        new("ReapTheWhirlwind", "SrcValue", "Distance", [1000], [875], "Janna/Patch_history V1.0.0.138, Monsoon: knockback distance 875 from 1000."),
        new("ReapTheWhirlwind", "SrcValue", "IdealDistance", [1000], [875], "Janna/Patch_history V1.0.0.138, Monsoon: knockback distance 875 from 1000."),
        // Kassadin.
        new("RiftWalk", "SrcValueByLevel", "Damage", [60, 90, 120], [60, 70, 80],
            "Kassadin/Patch_history V1.0.0.143, Riftwalk: \"Base damage reduced to 60 / 70 / 80 from 60 / 90 / 120.\""),
        new("RiftWalk", "SpellDamageRatio", null, [0.5], [0.8], "Kassadin/Patch_history V1.0.0.143, Riftwalk: \"AP ratio increased to 80% AP from 50% AP.\""),
        // Kayle.
        new("JudicatorDivineBlessing", "SrcValueByLevel", "HealLevel", [45, 85, 125, 165, 205], [60, 105, 150, 195, 240],
            "Kayle/Patch_history V1.0.0.138, Divine Blessing: \"Heal amount increased to 60 / 105 / 150 / 195 / 240 from 45 / 85 / 125 / 165 / 205.\""),
        new("JudicatorDivineBlessing", "SrcValueByLevel", "MoveSpeedMod", [0.15, 0.17, 0.19, 0.21, 0.23], [0.18, 0.21, 0.24, 0.27, 0.30],
            "Kayle/Patch_history V1.0.0.138, Divine Blessing: movement speed 18 / 21 / 24 / 27 / 30% from 15 / 17 / 19 / 21 / 23%."),
        new("JudicatorDivineBlessing", "Duration", null, [2.5], [3], "Kayle/Patch_history V1.0.0.138, Divine Blessing: movement speed duration 3 seconds from 2.5."),
        new("JudicatorRighteousFuryAttack", "Src1Value", null, [0.2], [0.4],
            "Kayle/Patch_history V1.0.0.145, Righteous Fury: active ability power ratio 40% AP from 20% AP."),
        // Lee Sin (patch history on the League of Legends wiki; the 150 data agrees: BlindMonkWOne/WTwo Effect2 5 / 9 / 13 / 17 / 21, cooldown 9).
        new("BlindMonkWTwo", "SrcValueByLevel", "LifestealPercent", [0.05, 0.10, 0.15, 0.20, 0.25], [0.05, 0.09, 0.13, 0.17, 0.21],
            "Lee_Sin/Patch_history V1.0.0.139, Iron Will: \"Bonus sustain reduced to 5 / 9 / 13 / 17 / 21% from 5 / 10 / 15 / 20 / 25%.\""),
        // The manager puts Safeguard on cooldown itself: CD + what is left of the 3 s window for the second cast. 132: 5 + 3 = the data's 8;
        // 150 data says 9, so CD 6 (deduction from the data, the script for 150 is not available).
        new("BlindMonkWManager", "SrcValueByLevel", "CD", [5, 5, 5, 5, 5], [6, 6, 6, 6, 6],
            "Lee_Sin/Patch_history V1.0.0.139, Safeguard: cooldown 9 seconds from 8 (150 data: Cooldown 9)."),
        new("BlindMonkQTwoDash", "Src1Value", null, [0.1], [0.08],
            "Lee_Sin/Patch_history V1.0.0.133, Resonating Strike: bonus damage 8% of the target's missing health from 10%."),
        new("BlindMonkPassive", "Delta", null, [0.5], [0.4],
            "Lee_Sin/Patch_history V1.0.0.133, Flurry: attack speed 40% from 50%."),
        // Master Yi.
        new("Highlander", "DurationByLevel", null, [6, 9, 12], [8, 10, 12],
            "Master_Yi/Patch_history V1.0.0.139, Highlander: duration 8 / 10 / 12 seconds from 6 / 9 / 12 (150 data Effect1 8 / 10 / 12)."),
        // Miss Fortune.
        new("MissFortuneRShotExtra", "Src2Value", null, [1.15], [1.2],
            "Miss_Fortune/Patch_history V1.0.0.139, Double Up: bounce damage 120% from 115%."),
        new("MissFortuneScatterAoE", "SrcValueByLevel", "MoveSpeedMod", [-0.2, -0.25, -0.3, -0.35, -0.4], [-0.2, -0.28, -0.36, -0.44, -0.52],
            "Miss_Fortune/Patch_history V1.0.0.142, Make It Rain: slow 20 / 28 / 36 / 44 / 52% from 20 / 25 / 30 / 35 / 40%."),
        // Strut: 25 movement speed once she has not been hurt for the debuff's duration, then +N per second up to 70. 150 tooltip
        // (game_character_passiveDescription_MissFortune): "After 5 seconds ... 25 Movement Speed. This bonus increases by 9 each second up to ... 70."
        new("MissFortuneStrut", "Src2Value", null, [3.93], [9], "Miss_Fortune/Patch_history V1.0.0.147b, Strut: +9 movement speed per second (150 tooltip)."),
        new("MissFortuneStrut", "Duration", null, [7], [5], "Miss_Fortune/Patch_history V1.0.0.147b, Strut: active after 5 seconds without damage from 7 (150 tooltip)."),
        new("MissFortuneStrutDebuff", "Duration", null, [7], [5], "Miss_Fortune/Patch_history V1.0.0.147b, Strut: active after 5 seconds without damage from 7 (150 tooltip)."),
        // Nocturne.
        new("NocturneUmbraBlades", "SrcValueByLevel", "Heal", [15, 15, 15, 15, 15, 15, 20, 20, 20, 20, 20, 20, 25, 25, 25, 25, 25, 25],
            [10, 10, 10, 10, 10, 10, 18, 18, 18, 18, 18, 18, 26, 26, 26, 26, 26, 26],
            "Nocturne/Patch_history V1.0.0.140b, Umbra Blades: heal per hit 10 / 18 / 26 (levels 1 / 7 / 13) from 15 / 20 / 25."),
        new("NocturneUmbraBladesAttack", "SrcValueByLevel", "Heal", [15, 15, 15, 15, 15, 15, 20, 20, 20, 20, 20, 20, 25, 25, 25, 25, 25, 25],
            [10, 10, 10, 10, 10, 10, 18, 18, 18, 18, 18, 18, 26, 26, 26, 26, 26, 26],
            "Nocturne/Patch_history V1.0.0.140b, Umbra Blades: heal per hit 10 / 18 / 26 (levels 1 / 7 / 13) from 15 / 20 / 25."),
        new("NocturneShroudofDarkness", "Duration", null, [2], [1.5], "Nocturne/Patch_history V1.0.0.143, Shroud of Darkness: spell shield 1.5 seconds from 2."),
        // Nunu (patch history on the League of Legends wiki; the 150 data agrees: Consume Effect1 500-900, Ice Blast Effect4 3).
        new("Consume", "DamageByLevel", null, [400, 525, 650, 775, 900], [500, 600, 700, 800, 900],
            "Nunu/Patch_history V1.0.0.142, Consume: \"Base damage increased to 500 / 600 / 700 / 800 / 900 from 400 / 525 / 650 / 775 / 900.\""),
        // The other branch is the damage to Dragon and Baron Nashor (targets with ResistantSkin): 50% in 132, 100% in 150.
        new("Consume", "DamageByLevel", null, [200, 262.5, 325, 387.5, 450], [500, 600, 700, 800, 900],
            "Nunu/Patch_history V1.0.0.142, Consume: damage to Dragon and Baron Nashor increased to 100% from 50%."),
        new("IceBlast", "Duration", null, [4], [3], "Nunu/Patch_history V1.0.0.146, Ice Blast: \"Slow duration reduced to 3 seconds from 4.\""),
        new("Visionary_Counter", "Value2", null, [7], [5], "Nunu/Patch_history V1.0.0.142, Visionary: \"Attacks reduced to 5 from 7.\""),
        // Olaf. Ragnarok's armor and magic resist are the patch Patches/OlafRagnarok.lua, which adds this variable to both stats.
        new("OlafRagnarok", "SrcValueByLevel", "DamageAbsorption", [20, 30, 40], [30, 45, 60],
            "Olaf/Patch_history V1.0.0.135, Ragnarok: \"Now grants 30 / 45 / 60 armor and magic resist instead of 20 / 30 / 40 flat damage reduction.\" (150 data Effect1)"),
        // Leona. The script puts Shield of Daybreak on cooldown itself when the empowered attack is spent (SpellCooldown x (1 + CDR)).
        new("LeonaShieldOfDaybreak", "SrcValueByLevel", "SpellCooldown", [12, 11, 10, 9, 8], [11, 10, 9, 8, 7],
            "Leona/Patch_history V1.0.0.150, Shield of Daybreak: \"Cooldown now matches its tooltip (11 / 10 / 9 / 8 / 7 seconds).\" (150 data Cooldown 11-7)"),
        // Kog'Maw.
        new("KogMawVoidOozeMissile", "SrcValueByLevel", "SlowPercent", [-0.28, -0.36, -0.44, -0.52, -0.6], [-0.20, -0.28, -0.36, -0.44, -0.52],
            "Kog'Maw/Patch_history V1.0.0.139, Void Ooze: \"Slow amount reduced to 20 / 28 / 36 / 44 / 52% from 28 / 36 / 44 / 52 / 60%.\" (150 data Effect2)"),
        // Living Artillery: the base damage is multiplied for a champion (2.5 = +150%); 150: +125% (150 data Effect3 125, tooltip "@Effect3Amount@% bonus damage to Champions").
        new("KogMawLivingArtillery", "Src2Value", null, [2.5], [2.25],
            "Kog'Maw/Patch_history V1.0.0.140b, Living Artillery: \"Damage bonus to champions reduced to 125% from 150%.\""),
        // The extra cost is 40 per recent cast, capped (MO_MIN 160: 40 + 160 = 200 mana at most), the stacks capped at 5.
        new("KogMawLivingArtillery", "MaxStack", null, [5], [10],
            "Kog'Maw/Patch_history V1.0.0.142, Living Artillery: \"Maximum stack count increased to 10 from 5.\""),
        new("KogMawLivingArtillery", "Src1Value", null, [160], [360],
            "Kog'Maw/Patch_history V1.0.0.142, Living Artillery: \"Max mana cost increased to 400 from 200.\" (40 + 360; 150 data Effect5 400)"),
        // Karthus. Wall of Pain's debuff is the patch Patches/WallofPainExtra.lua (no armor, magic resist as a percentage).
        new("WallOfPain", "SrcValueByLevel", "ArmorMod", [-15, -20, -25, -30, -35], [-0.15, -0.15, -0.15, -0.15, -0.15],
            "Karthus/Patch_history V1.0.0.146, Wall of Pain: \"Magic resist reduction changed to 15% at all ranks from a flat 15 / 20 / 25 / 30 / 35.\" (150 data Effect1 15)"),
        // Malphite.
        new("Landslide", "Src2Value", null, [0.5], [0.3], "Malphite/Patch_history V1.0.0.143, Ground Slam: \"Armor ratio reduced to 30% armor from 50% armor.\" (150 data Effect3 30)"),
        new("Landslide", "SpellDamageRatio", null, [0], [0.2], "Malphite/Patch_history V1.0.0.143, Ground Slam: \"New Effect: Has a 20% AP ratio.\""),
        new("Landslide", "Duration", null, [4], [3], "Malphite/Patch_history V1.0.0.143, Ground Slam: attack speed slow duration 3 seconds from 4 (150 data Effect4 3)."),
        new("UFSlash", "Range", null, [300], [325], "Malphite/Patch_history V1.0.0.135, Unstoppable Force: \"Impact radius increased to 325 from 300.\""),
        // Morgana.
        new("SoulShackles", "SpellDamageRatio", null, [0.8], [0.7], "Morgana/Patch_history V1.0.0.133, Soul Shackles: AP ratio 0.7 from 0.8 (150 data Coefficient 0.7)."),
        new("SoulShackles", "TimeBetweenExecutions", null, [0.5], [0.25],
            "Morgana/Patch_history V1.0.0.143, Soul Shackles: \"Tether range update rate increased to every 0.25 seconds from 0.5.\""),
        new("EmpathizeAura", "SrcValueByLevel", "newVampPercent", [0.1, 0.1, 0.1, 0.1, 0.1, 0.1, 0.2, 0.2, 0.2, 0.2, 0.2, 0.2, 0.3, 0.3, 0.3, 0.3, 0.3, 0.3],
            [0.1, 0.1, 0.1, 0.1, 0.1, 0.1, 0.15, 0.15, 0.15, 0.15, 0.15, 0.15, 0.2, 0.2, 0.2, 0.2, 0.2, 0.2],
            "Morgana/Patch_history V1.0.0.140, Soul Siphon: \"Spell vamp reduced to 10 / 15 / 20% from 10 / 20 / 30%.\""),
        // Lux. The cooldown counted from the cast is the patch Patches/LuxLightstrikeKugel.lua.
        new("LuxLightstrikeKugel", "SrcValueByLevel", "LSCooldown", [9, 9, 9, 9, 9], [10, 10, 10, 10, 10],
            "Lux/Patch_history V1.0.0.135, Lucent Singularity: \"Cooldown increased to 10 seconds from 9.\" (150 data Cooldown 10)"),
        // NOT RETAIL, measured: Riot's 1.0.0.150/151 servers sent Dragon Strike's pull to the flag (JarvanIVDragonStrikePH, gravity 1,
        // IdealDistance 500) as a fixed 0.307 s dash (median of 93, 171 to 708 units), where the shipped 1400 gives 500 / 1400 = 0.357 s;
        // 500 / 0.3071 = 1628.
        new("JarvanIVDragonStrikePH", "Speed", null, [1400.0], [1628.0],
            "NOT RETAIL: Riot 1.0.0.150/151 replays (owner, 20 December 2026): Dragon Strike's pull lasts 0.307 s, 500 / 1628."),
    ];
}

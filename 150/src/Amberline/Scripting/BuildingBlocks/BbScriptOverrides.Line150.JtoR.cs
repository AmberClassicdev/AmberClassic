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
    ];
}

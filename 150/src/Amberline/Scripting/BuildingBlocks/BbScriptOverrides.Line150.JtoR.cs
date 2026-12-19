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
    ];
}

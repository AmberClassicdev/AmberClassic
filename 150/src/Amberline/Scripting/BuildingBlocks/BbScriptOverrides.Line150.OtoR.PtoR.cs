namespace Amberline.Scripting.BuildingBlocks;

/// <summary>NOT RETAIL, port 150: 1.0.0.133-1.0.0.150 values for the 1.0.0.132 scripts of Pantheon, Poppy, Renekton, Riven and Rumble (see BbScriptOverrides.Line150.OtoR.cs).</summary>
internal static partial class BbScriptOverridesLine
{
    private static BbScriptOverrides.Row[] ChampionsPtoR =>
    [
        // Renekton. Slice and Dice: the furious dash's armor reduction (SelfExecute of Slice, RenektonSliceAndDice, and of Dice, RenektonDice; each
        // hands ArmorShred to RenektonSliceAndDiceDebuff).
        new("RenektonSliceAndDice", "SrcValueByLevel", "ArmorShred", [-0.15, -0.175, -0.2, -0.225, -0.25], [-0.15, -0.2, -0.25, -0.3, -0.35],
            "Renekton/Patch_history V1.0.0.140b: \"Fury armor reduction increased to 15 / 20 / 25 / 30 / 35% from 15 / 17.5 / 20 / 22.5 / 25%.\""),
        new("RenektonDice", "SrcValueByLevel", "ArmorShred", [-0.15, -0.175, -0.2, -0.225, -0.25], [-0.15, -0.2, -0.25, -0.3, -0.35],
            "Renekton/Patch_history V1.0.0.140b: \"Fury armor reduction increased to 15 / 20 / 25 / 30 / 35% from 15 / 17.5 / 20 / 22.5 / 25%.\""),

        // Rumble. Flamespitter: six sprays in three seconds (RumbleFlameThrower, every 0.5 s from the start), each a sixth of the total
        // (132: 15 x 6 = 90 ... 75 x 6 = 450; the 0.225 AP per spray is the 135% AP of the wiki of October 2012).
        new("RumbleFlameThrowerSpray", "SrcValueByLevel", "Damage", [15, 30, 45, 60, 75], [90.0 / 6, 160.0 / 6, 230.0 / 6, 300.0 / 6, 370.0 / 6],
            "Rumble/Patch_history V1.0.0.144: \"Base damage reduced to 90 / 160 / 230 / 300 / 370 from 90 / 180 / 270 / 360 / 450.\" (a sixth per spray)"),
        new("RumbleFlameThrowerSpraySuper", "SrcValueByLevel", "Damage", [15, 30, 45, 60, 75], [90.0 / 6, 160.0 / 6, 230.0 / 6, 300.0 / 6, 370.0 / 6],
            "Rumble/Patch_history V1.0.0.144: \"Base damage reduced to 90 / 160 / 230 / 300 / 370 from 90 / 180 / 270 / 360 / 450.\" (a sixth per spray)"),
        // Danger Zone: the 132 scripts multiply by 1.3; the 1.0.0.144 note (copied on the wiki of October 2012, V1.0.0.144) says "Junkyard Titan:
        // Danger Zone damage bonus reduced to 25% from 30%", and every 1.0.0.150 tooltip says 25% (Flamespitter "Deals 25% bonus damage", Electro
        // Harpoon "Damage and slow percentage increased by 25%", Scrap Shield "25% increase in shield health and Movement Speed").
        new("RumbleFlameThrowerSpraySuper", "Src2Value", "Damage", [1.3], [1.25],
            "V1.0.0.144 (patch notes): \"Junkyard Titan: Danger Zone damage bonus reduced to 25% from 30%.\" 150 tooltip: \"Danger Zone Bonus: Deals 25% bonus damage.\""),
        new("RumbleGrenadeMissile", "Src1Value", "Dmg", [1.3], [1.25],
            "V1.0.0.144 (patch notes): \"Danger Zone damage bonus reduced to 25% from 30%.\" 150 tooltip: \"Damage and slow percentage increased by 25%.\""),
        new("RumbleGrenadeMissile", "Src1Value", "AP", [1.3], [1.25],
            "V1.0.0.144 (patch notes): \"Danger Zone damage bonus reduced to 25% from 30%.\" 150 tooltip: \"Damage and slow percentage increased by 25%.\""),
        new("RumbleGrenadeMissile", "Src1Value", "SlowAmount", [1.3], [1.25],
            "V1.0.0.144 (patch notes): \"Danger Zone damage bonus reduced to 25% from 30%.\" 150 tooltip: \"Damage and slow percentage increased by 25%.\""),
        new("RumbleShield", "Src1Value", "DamageBlock", [1.3], [1.25],
            "V1.0.0.144 (patch notes): \"Danger Zone damage bonus reduced to 25% from 30%.\" 150 tooltip: \"25% increase in shield health and Movement Speed.\""),
        new("RumbleShield", "Src1Value", "SpeedBoost", [1.3], [1.25],
            "V1.0.0.144 (patch notes): \"Danger Zone damage bonus reduced to 25% from 30%.\" 150 tooltip: \"25% increase in shield health and Movement Speed.\""),
    ];
}

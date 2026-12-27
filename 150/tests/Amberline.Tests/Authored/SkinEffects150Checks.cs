using Amberline.Core;
using Amberline.Data;
using Amberline.Scripting.BuildingBlocks;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Skins of 1.0.0.133-150 whose effects the 1.0.0.132 scripts do not know: Riot's server sends a skin's variant itself
/// (Shadow Shyvana and Underworld Twisted Fate in the 1.0.0.150/151 replays), so the patches put the variant under a skin test.
/// These checks read the scripts as the server loads them.
/// </summary>
public static class SkinEffects150Checks
{
    private static List<BbBlock> Blocks(string name)
    {
        var load = BbScriptLoader.Load(GameDataPaths.Default, $"Spells/{name}.luaobj");
        TestAssert.True(load.IsClean, $"{name} loads cleanly");
        return load.Script!.Walk().Select(entry => entry.Block).ToList();
    }

    private static int Creates(List<BbBlock> blocks, string effect) =>
        blocks.Count(block => block.Function == "BBSpellEffectCreate" && string.Equals(block.Text("EffectName"), effect, StringComparison.OrdinalIgnoreCase));

    // Script, plain effect, the skin's variant: each create of the plain name has its variant beside it.
    private static readonly (string Script, string Plain, string Variant)[] Pairs =
    [
        ("ShyvanaDoubleAttackHit", "shyvana_doubleAttack_tar.troy", "shyvana_doubleAttack_tar_Shadow.troy"),
        ("ShyvanaDoubleAttackDragon", "shyvana_flameBreath_reignite.troy", "shyvana_flameBreath_reignite_shadow.troy"),
        ("ShyvanaFireballMissile", "shyvana_flameBreath_tar_02.troy", "shyvana_flameBreath_tar_Shadow.troy"),
        ("ShyvanaFireballMissileMinion", "shyvana_flameBreath_indicator.troy", "shyvana_flameBreath_indicator_Shadow.troy"),
        ("ShyvanaImmolationAura", "shyvana_scorchedEarth_unit_tar.troy", "shyvana_scorchedEarth_unit_tar_Shadow.troy"),
        ("ShyvanaIDApplicator", "shyvana_scorchedEarth_dragon_01_trail.troy", "shyvana_scorchedEarth_dragon_01_trail_Shadow.troy"),
        ("ShyvanaTransformDamage", "shyvana_ult_tar.troy", "shyvana_ult_tar_shadow.troy"),
        ("CardmasterStack", "CardmasterStackAttack_tar.troy", "UnderworldCardmasterStackAttack_tar.troy"),
        ("Gate", "GateMarker_green.troy", "GateMarker_green_Underworld.troy"),
        ("SwainTorment", "swain_torment_dot.troy", "swain_torment_dot_grand.troy"),
        ("SwainShadowGrasp", "swain_shadowGrasp_transform.troy", "swain_shadowgrasp_transform_grand.troy"),
        ("SwainShadowGraspRoot", "swain_shadowGrasp_magic.troy", "swain_shadowgrasp_magic_grand.troy"),
        ("SwainBeam", "swain_disintegrationBeam_beam.troy", "swain_disintegrationBeam_beam_Grand.troy"),
        ("SwainBeamMinion", "swain_disintegrationBeam_tar.troy", "swain_disintegrationBeam_tar_Grand.troy"),
        ("SwainMetaNuke", "swain_ult_tar.troy", "swain_ult_tar_grand.troy"),
        ("XerathArcaneBarrage", "Xerath_E_cas_green.troy", "Xerath_DarkIron_E_cas_green.troy"),
        ("XerathArcaneBarrageMinion", "Xerath_Barrage_tar.troy", "Xerath_DarkIron_Barrage_tar.troy"),
        ("XerathArcanopulseBall", "Xerath_beam_cas.troy", "Xerath_DarkIron_Beam_cas.troy"),
        ("XerathArcanopulseDamage", "Xerath_beam_hit.troy", "Xerath_DarkIron_beam_hit.troy"),
        ("XerathArcanopulseDamageExtended", "XerathR_beam.troy", "XerathR_DarkIron_beam.troy"),
        ("XerathMageChains", "xerath_magechains_buf.troy", "xerath_DarkIron_magechains_buf.troy"),
        ("UrgotHeatseekingLineMissile", "UrgotHeatSeekingMissile_tar.troy", "urgotheatseekingmissile_battlecast_tar.troy"),
        ("UrgotSwap2", "UrgotSwapTarget.troy", "urgotswaptarget_battlecast.troy"),
        ("UrgotSwapDef", "UrgotSwapDef.troy", "urgotswapdef_battlecast.troy"),
        ("BantamTrap", "ShroomMine.troy", "teemo_panda_shroommine.troy"),
    ];

    [Check("authored150.skins-133-150-send-their-variants")]
    public static void SkinsSendTheirVariants()
    {
        foreach (var (script, plain, variant) in Pairs)
        {
            var blocks = Blocks(script);
            var plainCount = Creates(blocks, plain);
            TestAssert.True(plainCount > 0, $"{script} still creates {plain} for the other skins");
            TestAssert.Equal(plainCount, Creates(blocks, variant), $"{script}: one {variant} beside each {plain}");
        }
        // The Gate marker's other team gets the skin's red marker.
        TestAssert.True(Blocks("Gate").Any(block => block.Function == "BBSpellEffectCreate" &&
            string.Equals(block.Text("EffectNameForOtherTeam"), "GateMarker_red_Underworld.troy", StringComparison.OrdinalIgnoreCase)), "red Underworld marker");
    }

    // swain_metamorph.troy draws a texture the client does not have for Grand Admiral Swain only (150/scripts/Patches/SwainMetamorphism.lua).
    [Check("authored150.grand-admiral-swain-changes-form-without-the-broken-effect")]
    public static void GrandAdmiralSwainChangesFormWithoutTheBrokenEffect()
    {
        foreach (var skin in new[] { 0, 3 })
        {
            using var match = new Match("Swain", foeChampion: "Orianna");
            match.Hero.SkinId = skin;
            match.Learn(1);
            match.Hero.Position = new Position2(7000, 7000);
            match.Foe.Position = new Position2(12000, 12000);
            match.Refill();
            match.Advance(0.5);
            TestAssert.True(match.Cast(3, match.Hero), "Ravenous Flock is accepted");
            match.Advance(1.0);
            TestAssert.True(match.Cast(3, match.Hero), "the toggle-off press is accepted");
            match.Advance(1.0);
            int Sent(string name) => match.Log.EffectCalls.Count(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase));
            TestAssert.Equal(skin == 3 ? 0 : 2, Sent("swain_metamorph.troy"), $"skin {skin}: swain_metamorph, once each way");
            TestAssert.Equal(1, Sent("swain_metamorph_02.troy"), $"skin {skin}: swain_metamorph_02");
            TestAssert.Equal(skin == 3 ? 1 : 0, Sent("swain_grand_metamorphism_demonform.troy"), $"skin {skin}: the skin's own effect on");
            TestAssert.Equal(skin == 3 ? 1 : 0, Sent("swain_grand_metamorh_human.troy"), $"skin {skin}: the skin's own effect off");
        }
    }

    [Check("authored150.every-spell-patch-applies")]
    public static void EverySpellPatchApplies()
    {
        // A patch that no longer matches its 132 script makes that script read as an error: every patch of a spell or buff loads cleanly.
        var folder = Path.Combine(GameDataPaths.AuthoredRoot!, "Patches");
        var failed = new List<string>();
        foreach (var file in Directory.EnumerateFiles(folder, "*.lua"))
        {
            var name = Path.GetFileNameWithoutExtension(file);
            if (name.StartsWith("CharScript", StringComparison.Ordinal) || int.TryParse(name, out _)) continue;
            var load = BbScriptLoader.Load(GameDataPaths.Default, $"Spells/{name}.luaobj");
            if (!load.IsClean) failed.Add(name);
        }
        TestAssert.Equal(0, failed.Count, "patches that do not apply: " + string.Join(", ", failed));
    }
}

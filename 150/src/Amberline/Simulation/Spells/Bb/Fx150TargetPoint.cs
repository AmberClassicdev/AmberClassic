namespace Amberline.Simulation.Spells.Bb;

/// <summary>
/// The target point (second position) of a 1.0.0.150 FXCreateGroup made by a script without a target object. Riot's server left it at the
/// world origin, height 0, whatever TargetPosVar said: 31 584 creates with target 0 in the 1.0.0.150/151 replays (Lux, Orianna, Gragas, Riven ...).
/// The names below went out with the effect's own point there instead (4 000 creates, never the origin but for a few of ZiggsEMine and
/// Diana_R_teleport_success); no script parameter tells the two apart. An effect with a target object is not concerned.
/// </summary>
internal static class Fx150TargetPoint
{
    // Stems; a skin's variant starts with the same stem (Diana_R_tar_valkyrie, Syndra_SphereOutRed, ZiggsQBounce_Pool).
    private static readonly string[] OwnPoint =
    [
        "Diana_R_tar", "Diana_R_teleport_success", "Elise_spider_E_peak_sound", "Jayce_Jump_Reticle", "Nautilus_Q_impact_miss",
        "Nautilus_R_tar_impact", "Syndra_SphereOut", "ZiggsEMine", "ZiggsE_Mis_Small", "ZiggsE_mis_mineopen", "ZiggsE_red", "ZiggsQBounce",
        "ZiggsQExplosion", "Zyra_E_sequence_impact", "zyra_seed_death_sound",
    ];

    // Bound effects whose 1.0.0.132 script names PosVar, and two unbound ones, that Riot's 150/151 server sent without a direction (3 587
    // creates of 3 587).
    private static readonly HashSet<string> Unturned = new(StringComparer.OrdinalIgnoreCase)
    {
        "Ahri_Orb_tar.troy", "VoidlingFlash.troy", "akali_shadowDance_tar.troy", "blindmonk_resonatingstrike_tar_sound.troy",
        "bloodLust_flame.troy", "irelia_gotasu_tar.troy", "monkeyKing_Q_unit_tar.troy", "xenZiou_ult_cas.troy", "Jayce_Jump_Reticle.troy", "zyra_seed_death_sound.troy",
        // Bound to a marker by their script and sent bound without a direction (113 of 113, 26 of 26, 9 of 9 in 1.0.0.150); ours leave unbound at the marker's point.
        "JarvanDemacianStandard_hit.troy", "wallofpain__new_beam.troy", "LuxMaliceCannon_beam.troy",
    };

    // Creates of 1.0.0.132 scripts that name a target object (the caster, mostly) and that Riot's 150/151 server sent with target 0: 4 200 of
    // 4 200 (gragas_barrelfoam 189, KogMawVoidOoze_red 279, LayWaste_tar 125, LuxLightstrike_mis 588, Riftwalk_Flash 134 ...).
    private static readonly HashSet<string> Targetless = new(StringComparer.OrdinalIgnoreCase)
    {
        "gragas_barrelboom.troy", "gragas_barrelfoam.troy", "gragas_bodySlam_cas_03.troy", "gragas_barrelboom_classy.troy",
        "gragas_barrelfoam_classy.troy", "gragas_caskboom_classy.troy", "GangPlank_SpecialForces_R_point.troy", "GangPlank_SpecialForces_R_tar.troy",
        "GangPlank_SpecialForces_R_SpotLight.troy", "GangPlank_SpecialForces_R_Indicator_Green.troy", "GangPlank_SpecialForces_R_Indicator_Red.troy", "JarvanCataclysm_tar.troy",
        "KogMawVoidOoze_green.troy", "KogMawVoidOoze_red.troy", "LayWaste_point.troy", "LayWaste_tar.troy",
        "leBlanc_slide_impact_self.troy", "leBlanc_slide_impact_self_ult.troy", "LuxBlitz_nova.troy", "LuxLightstrike_mis.troy",
        "LuxLightstrike_tar_green.troy", "LuxLightstrike_tar_red.troy", "pirate_cannonBarrage_aoe_indicator_green.troy",
        "pirate_cannonBarrage_aoe_indicator_red.troy", "pirate_cannonBarrage_point.troy", "pirate_cannonBarrage_tar.troy",
        "Riftwalk_Flash.troy", "Riftwalk_Flashback.troy",
        // The same in 1.0.0.150, 151 and 152 replays: 1 893 of 1 893.
        "AlzaharNullZoneFlash.troy", "AlzaharVoidPortal_flat_green.troy", "AlzaharVoidPortal_flat_red.troy", "maoki_torrent_cas_01.troy",
        "maoki_torrent_01_teamID_green.troy", "maoki_torrent_01_teamID_red.troy", "maoki_torrent_deflect_self_cas.troy",
        "maoki_torrent_deflect_cas_02.troy", "nassus_spiritFire_warning.troy", "nassus_spiritFire_afterburn.troy", "nassus_spiritFire_tar_green.troy",
        "nassus_spiritFire_tar_red.troy", "TormentedSoil_green_tar.troy", "TormentedSoil_red_tar.troy",
    };

    internal static bool HasNoTarget(string effect) => Targetless.Contains(effect);

    internal static bool HasNoDirection(string effect) => Unturned.Contains(effect);

    internal static bool IsOrigin(string effect) =>
        !Array.Exists(OwnPoint, stem => effect.StartsWith(stem, StringComparison.OrdinalIgnoreCase));
}

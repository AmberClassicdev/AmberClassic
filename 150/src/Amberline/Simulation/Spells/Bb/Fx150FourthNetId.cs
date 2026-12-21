namespace Amberline.Simulation.Spells.Bb;

/// <summary>
/// The effects Riot's 1.0.0.150 server sent with a fourth net id (FXCreateGroup entry @0xC), the unit whose script created them: at least 90 %
/// of at least 5 sends of each name in the LoLReplay replays of 150/replays (3 in 1.0.0.150, 1 in 1.0.0.1501, 73 in 1.0.0.151 of the same protocol),
/// 20 December 2026. Rengar's RengarQ_tar (767 of 827), every Rengar, Olaf and Maokai effect, Nautilus's passive... Our scripts' creates sent none.
/// Names sent both ways (hit effects shared with the engine's own pass, BloodSlash, globalhit_*) are left out: no rule tells them apart.
/// Reconstruction: which script parameter set it on Riot's server is not known; the unit is the script's caster (else its owner), as for the
/// engine's hit effects (BbHookRouter.DrawDefaultEffect).
/// </summary>
internal static class Fx150FourthNetId
{
    internal static readonly HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        "Ahri_FoxFire_tar.troy", "AlphaStrike_tar.troy", "BlindShot_tar.troy", "BrandPOF_tar_green.troy", "BrandPOF_tar_red.troy",
        "CardmasterStackAttack_tar.troy", "CardmasterTeleport_green.troy", "CardmasterTeleport_red.troy", "CassTwinFang_tar.troy",
        "CausticWake_tar.troy", "CrypticGaze_tar.troy", "Dazzle_tar.troy", "Elise_human_E_tar.troy", "Elise_human_E_tar2.troy",
        "Elise_human_Q_tar.troy", "Elise_human_W_heal_buff.troy", "Elise_spider_E_descent_sound.troy", "Elise_spider_E_dragline.troy",
        "Elise_spider_E_dragline_drop.troy", "Elise_spider_E_enemy_indicator.troy", "Elise_spider_E_enemy_spiderindicator.troy",
        "Elise_spider_E_indicator.troy", "Elise_spider_E_indicator_red.troy", "Elise_spider_E_peak_sound.troy", "Elise_spider_Q_tar.troy",
        "Evelynn_Q_tar.troy", "Evelynn_R_tar.troy", "Ezreal_arcaneshift_tar.troy", "Fling_tar.troy", "ForcePulse_tar.troy",
        "GangPlank_SpecialForces_R_tar.troy", "GateMarker_green.troy", "GateMarker_red.troy", "GateMarker_red_Underworld.troy",
        "Graves_ChargedShotXplode_tar.troy", "HeadButt_tar.troy", "HuntersCall_eff2.troy", "Intervention_tar.troy", "Khazix_E_cas.troy",
        "Khazix_E_land.troy", "Khazix_E_unit_tar.troy", "Khazix_P_Damage_buf_L.troy", "Khazix_P_Damage_buf_L_Evo.troy",
        "Khazix_P_Damage_buf_L_EvoR.troy", "Khazix_P_Damage_buf_R.troy", "Khazix_P_Damage_buf_R_Evo.troy",
        "Khazix_P_Damage_buf_R_EvoR.troy", "Khazix_P_tar.troy", "Khazix_Q_Alone_buf.troy", "Khazix_Q_Alone_buf_minion.troy",
        "Khazix_Q_Alone_ring.troy", "Khazix_Q_alone_tar.troy", "Khazix_Q_evolved_alone_tar.troy", "Khazix_Q_evolved_tar.troy",
        "Khazix_Q_tar.troy", "Khazix_R_evo_invis_cas.troy", "Khazix_R_invis_cas.troy", "Khazix_R_invis_end.troy", "Khazix_W_detonate.troy",
        "Khazix_W_detonate_enhanced.troy", "Khazix_W_heal.troy", "Khazix_Stealth_Evolved.troy", "KogMawCausticSpatter_tar.troy", "KogMawSpatter_crit.troy",
        "Lulu_E_shield_01.troy", "Lulu_E_tar.troy", "Lulu_R_cas.troy", "Lulu_R_expire.troy", "Lulu_W_buf_01.troy", "Lulu_W_buf_02.troy",
        "Lulu_W_polymorph_01.troy", "Lulu_W_tar_01.troy", "Maokai_Heal.troy", "Nautilus_W_aoe_dot_impact.troy",
        "Nautilus_passive_impact.troy", "Nautilus_passive_root_02.troy", "Null_Lance_tar.troy", "PirateCutlass_trail.troy",
        "RelentlessAssault_tar.troy", "RengarEMax_tar.troy", "RengarE_tar.troy", "RengarQMax_tar.troy", "RengarQ_tar.troy",
        "RengarREffect.troy", "RengarRVanish.troy", "RengarR_cast.troy", "RengarWHeal.troy", "RengarWMax_tar.troy", "RengarWRoar.troy",
        "RengarWRoarMax.troy", "RengarW_tar.troy", "Rengar_LeapEnd.troy", "Rengar_LeapSound.troy", "Rengar_LeapStart.troy",
        "Roulette_hit.troy", "ShacoBox_hit.troy", "SonaCrescendo_buf.troy", "SonaHymnofValor_tar.troy",
        "SonaPowerChord_AriaofPerseverance_tar.troy", "SonaPowerChord_HymnofValor_tar.troy", "SonaPowerChord_SongofSelerity_tar.troy",
        "SonaRotShield_buf.troy", "SonaSongofDiscord_tarB.troy", "StaticField_hit.troy", "Summoner_Burn.troy",
        "Syndra_DarkSphere5_Enemy_idle.troy", "Syndra_DarkSphere5_idle.troy", "Syndra_DarkSphere_Enemy_idle.troy",
        "Syndra_DarkSphere_TimeWarning.troy", "Syndra_DarkSphere_TimeWarningRed.troy", "Syndra_DarkSphere_idle.troy",
        "Syndra_E5_trail.troy", "Syndra_E_hit.troy", "Syndra_E_impact.troy", "Syndra_E_trail.troy", "Syndra_Orbs_Death_JusticarEnemy.troy",
        "Syndra_Q5_fall.troy", "Syndra_Q5_fall_enemy.troy", "Syndra_Q5_land.troy", "Syndra_Q_fall.troy", "Syndra_Q_fall_enemy.troy",
        "Syndra_Q_hit.troy", "Syndra_Q_land.troy", "Syndra_RHit.troy", "Syndra_R_Spheres.troy", "Syndra_R_SpheresEnemy.troy",
        "Syndra_R_SpheresEnemy_Q5.troy", "Syndra_R_Spheres_Q5.troy", "Syndra_R_ready.troy", "Syndra_SphereOut.troy",
        "Syndra_SphereOutRed.troy", "Syndra_W5_cas.troy", "Syndra_W5_hit.troy", "Syndra_W5_land.troy", "Syndra_W5_tar2.troy",
        "Syndra_W_cas.troy", "Syndra_W_hit.troy", "Syndra_W_land.troy", "Syndra_W_tar2.troy", "UnderworldCardmasterStackAttack_tar.troy",
        "VladTransfusion_tar.troy", "akali_shadowSwipe_tar.troy", "blind_monk_ult_impact.troy", "bowmaster_enchantedArrow_tar.troy",
        "caitlyn_peaceMaker_tar.troy", "corki_gatlin_impact_buf.troy", "cryo_BasicAttack_tar.troy", "cryo_FrostBite_tar.troy",
        "deathFireGrasp_tar.troy", "feast_tar.troy", "garen_decisiveStrike_tar.troy", "garen_decisiveStrike_tar_02.troy",
        "globalhit_blue_tar.troy", "gragas_barrelboom.troy", "gragas_barrelfoam.troy", "gragas_caskboom.troy", "gragas_caskwine_tar.troy",
        "heimerdinger_hexTech_missile_tar.troy", "hextech_gunBlade_tar.troy", "jax_leapstrike_tar.troy", "katarina_deathLotus_tar.troy",
        "leBlanc_chaosOrb_impact_small_tar.troy", "maokai_GRAVEsapling_rdy_indicator_green.troy",
        "maokai_GRAVEsapling_rdy_indicator_red.troy", "maokai_elementalAdvance_mis.troy", "maokai_elementalAdvance_root_01.troy",
        "maokai_elementalAdvance_root_02.troy", "maokai_sapling_rdy_indicator_green.troy", "maokai_sapling_rdy_indicator_red.troy",
        "maokai_sapling_team_id_green.troy", "maokai_sapling_team_id_red.troy", "maoki_sapling_detonate.troy",
        "maoki_sapling_unit_tar.troy", "maoki_torrent_01_teamID_green.troy", "maoki_torrent_01_teamID_red.troy",
        "maoki_torrent_cas_01.troy", "maoki_torrent_damage_pulse.troy", "maoki_torrent_deflect_cas_02.troy",
        "maoki_torrent_deflect_self_cas.troy", "maoki_torrent_unit_tar.troy", "maoki_trunkSmash_unit_tar.troy",
        "maoki_trunkSmash_unit_tar_02.troy", "minotaurbasicattack_bld_tar.troy", "monkeyKing_decoy_tar.troy",
        "mordekaiser_cotg_tar_cas.troy", "olaf_axeThrow_tar.troy", "olaf_axeThrow_tar_02.troy", "olaf_axeThrow_tar_03.troy",
        "olaf_recklessSwing_tar_02.troy", "olaf_recklessSwing_tar_03.troy", "olaf_recklessSwing_tar_04.troy",
        "olaf_recklessSwing_tar_05.troy", "olaf_waterLog_Slow.troy", "olaf_waterLog_debuf.troy", "permission_mana_flare_tar.troy",
        "permission_shadowbolt_tar.troy", "pirate_cannonBarrage_tar.troy", "pirate_parley_tar.troy", "reckoning_tar.troy",
        "sound_impact_01.troy", "tristana_bustershot_tar.troy", "tristana_explosiveShot_tar.troy", "voidslash_tar.troy",
        "yeti_Consume_tar.troy", "yeti_iceBlast_tar.troy",
    };
}

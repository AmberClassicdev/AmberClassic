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
    };

    internal static bool HasNoDirection(string effect) => Unturned.Contains(effect);

    internal static bool IsOrigin(string effect) =>
        !Array.Exists(OwnPoint, stem => effect.StartsWith(stem, StringComparison.OrdinalIgnoreCase));
}

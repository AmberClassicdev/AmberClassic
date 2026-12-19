using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Simulation.Maps;

/// <summary>
/// The new Twisted Treeline's two announcements of its own (1.0.0.150, Map10): OnCaptureAltar (an altar taken) and OnKillSpiderBoss
/// (Vilemaw slain), as 0x4B world events (<see cref="CombatPackets.OnCaptureAltar"/>, <see cref="CombatPackets.OnKillSpiderBoss"/>:
/// the ids, the params and the texts each reads). Both are chat lines only: Announcements_CLASSIC.ini gives the players' sections no Text
/// and no Sounds; the banner and the voice belong to the _Spectator sections (ids 121 and 123), which no Amberline client is.
/// Reconstruction (the 1.0.0.150 client does not say who the server sent them to): every client gets both. The texts name both sides
/// (OnCaptureAltar_YourTeam / _EnemyTeam, OnKillSpiderBoss_YourTeam / _EnemyTeam), the altars give both teams sight of themselves, and
/// RiotZed 4.17 sends the capture to both teams (game_treeline.cpp treeline_capture); RiotZed sends its later client's Vilemaw kill to the
/// killer's team only (marked UNKNOWN there), which would leave the shipped _EnemyTeam_chat line unused.
/// </summary>
public static class TreelineAnnouncements
{
    /// <summary>Vilemaw's character (LEVELS/Map10 NeutralMinionSpawn camp 7, DATA/Characters/TT_Spiderboss).</summary>
    public const string Vilemaw = "TT_Spiderboss";

    /// <summary>
    /// The capture of <paramref name="altar"/> (index 0 West = LeftAltar, 1 East = RightAltar, the client's "altar" token) by
    /// <paramref name="capturer"/>'s team. Reconstruction: the source is the first champion of that team standing on the altar when the
    /// capture completes (RiotZed 4.17 likewise takes the first of its list); null when there is none or the altar has no unit.
    /// </summary>
    public static PlaintextPacket? AltarCaptured(TwistedTreelineScript.AltarState altar, int index, Entity? capturer) =>
        altar.Unit is { } unit && capturer is not null && index is 0 or 1
            ? CombatPackets.OnCaptureAltar(capturer.NetId, unit.NetId, index)
            : null;

    /// <summary>
    /// Vilemaw's death (<c>CombatService.UnitDied</c>: the unit and its credited killer, already the champion behind a pet or a summon,
    /// <c>ResolveKillCredit</c>). The source is that champion ("@srctr name@ has defeated Vilemaw!"). Reconstruction: a death with no
    /// champion credited is not announced, since the line names one.
    /// </summary>
    public static PlaintextPacket? UnitDied(Entity unit, Entity? killer) =>
        unit.Kind == EntityKind.Neutral && string.Equals(unit.Name, Vilemaw, StringComparison.OrdinalIgnoreCase) &&
        killer is { UnitType: UnitType.Hero, Kind: EntityKind.Hero }
            ? CombatPackets.OnKillSpiderBoss(killer.NetId, unit.NetId)
            : null;
}

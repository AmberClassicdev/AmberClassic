using Amberline.Core;

namespace Amberline.Simulation.Combat;

/// <summary>The release line's part of <see cref="TurretRules"/> (the 1.0.0.126 line keeps its own copy of this file).</summary>
public static partial class TurretRules
{
    /// <summary>
    /// Owner decision (20 December 2026, "Suivre les replays"): lane turrets keep the inibins' 750, and their reach adds the turret's own radius
    /// (<see cref="ReachAddsTurretRadius"/>). Recorded 1.0.0.132 games (every Summoner's Rift replay): the centre-to-centre distance of a target
    /// standing still when shot stops sharply near 900, for minions and champions alike; 750 + 88.4 (the turret's radius) + the target's radius.
    /// That radius is the gameplay one (<see cref="Entity.CombatRadius"/>: 48 for a melee or caster minion, 65 for a cannon or super minion and
    /// most champions), not the movement one (35.74 and 55.74 for the minions). Measured again on 22 December 2026 (235 Summoner's Rift games,
    /// 27 883 shots at standing minions): 354 shots pass the reach with the movement radius, 6 pass the reach with the gameplay radius, and 51
    /// shots at champions fall between the two. 13 Twisted Treeline and 3 Winter Rift recordings agree (23
    /// shots between, none past). The other maps have no recorded turret shot to measure and keep the movement radius
    /// (<see cref="ReachUsesGameplayRadius"/>).
    /// The method was checked on caster minions hitting a turret: they stop at 690, 550 + 88.4 + the minion's radius. This replaces the 800 of
    /// 17 December 2026 (game 584: Ezreal at 823 from the turret's centre was not shot; the recorded rule reaches him).
    /// </summary>
    public const double LaneTurretRange = 750.0;

    /// <summary>
    /// Whether a lane turret answers a champion's call for help up to its whole attack reach. Recorded 1.0.0.132 games (22 December 2026, 244
    /// switches to a champion that had just hit a champion): 30 were on an aggressor beyond the 750 + its radius the call was limited to, and
    /// 4 of 8 on the Winter Rift. The other maps keep the limit: the Twisted Treeline has 5 recorded switches, none beyond it, and the Harrowing
    /// rift, the Crystal Scar and Map3 (the tutorial, and ARAM, which 1.0.0.132 did not have) have none.
    /// </summary>
    public static bool HelpUsesAttackReach => Data.GameData.Default.Paths.MapId is GameMaps.Normal or GameMaps.Winter;

    /// <summary>
    /// Whether a lane turret's reach takes the target's gameplay radius: on the three maps with recorded turret shots
    /// (<see cref="LaneTurretRange"/>). The others keep the movement radius.
    /// </summary>
    public static bool ReachUsesGameplayRadius =>
        Data.GameData.Default.Paths.MapId is GameMaps.Normal or GameMaps.TwistedTreeline or GameMaps.Winter;

    /// <summary>Whether a lane turret's reach adds its own radius to the target's (<see cref="CombatService.AttackReach"/>).</summary>
    public const bool ReachAddsTurretRadius = true;

    /// <summary>
    /// Owner decision (20 December 2026, "Suivre les replays"): a Summoner's Rift lane turret fires every 1.30 s for the first 10 minutes.
    /// Recorded 1.0.0.132 games (every Summoner's Rift replay, 4 478 intervals between two shots at one target, the server's send clock):
    /// median 1.297 s, middle half 1.289 to 1.304 s, against the 1.2 s of 12 November 2026 ("Match the footage"). After 10 minutes the
    /// recorded period shortens (median 1.22 s, spread 1.07 to 1.30 s) for a cause not found, so the turret keeps its own period from then on.
    /// The rows a turret's attack speed changes (Fortify) scale both alike. Twisted Treeline (1.56 s early in the recorded games) is not changed.
    /// </summary>
    public static double LaneShotPeriod(Entity turret, double period, double time) =>
        time < EarlyShotPeriodSeconds && IsLaneTurret(turret) && Data.GameData.Default.Paths.MapId is GameMaps.Normal or GameMaps.Harrowing &&
        !GameMaps.AramMatch
            ? period * (RecordedEarlyShotPeriod / ShotPeriodBeforeRecording)
            : period;

    private const double EarlyShotPeriodSeconds = 600.0;
    private const double RecordedEarlyShotPeriod = 1.30;
    private const double ShotPeriodBeforeRecording = 1.20;
}

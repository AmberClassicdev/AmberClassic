using Amberline.Core;

namespace Amberline.Simulation.Combat;

/// <summary>The release line's part of <see cref="TurretRules"/> (the 1.0.0.126 line keeps its own copy of this file).</summary>
public static partial class TurretRules
{
    /// <summary>
    /// Owner decision (20 December 2026, "Suivre les replays"): lane turrets keep the inibins' 750, and their reach adds the turret's own radius
    /// (<see cref="ReachAddsTurretRadius"/>). Recorded 1.0.0.132 games (every Summoner's Rift replay): the centre-to-centre distance of a target
    /// standing still when shot stops sharply near 900, for minions and champions alike; 750 + 88.4 (the turret's radius) + the target's radius.
    /// The method was checked on caster minions hitting a turret: they stop at 690, 550 + 88.4 + the minion's radius. This replaces the 800 of
    /// 17 December 2026 (game 584: Ezreal at 823 from the turret's centre was not shot; the recorded rule reaches him).
    /// </summary>
    public const double LaneTurretRange = 750.0;

    /// <summary>Whether a lane turret's reach adds its own radius to the target's (<see cref="CombatService.AttackReach"/>).</summary>
    public const bool ReachAddsTurretRadius = true;

    /// <summary>
    /// Owner decision (22 December 2026, "Oui, avec les valeurs 132"): the time between two shots of a lane turret follows how many turrets still
    /// stand on the map, both teams' and the fountains' counted, not the game time. Median seconds between two shots at one target, no stop and no
    /// turret destroyed between them, in the recorded 1.0.0.132 games (tours.md part 4): 46 Summoner's Rift games, 20 119 intervals, and 13
    /// Twisted Treeline games, 1 990 intervals, checked against the server's send clock. A second
    /// measure with its own decoder over 235 Summoner's Rift games gave the same values within 0.01 s, and the one at 5 turrets (110 shots, 8 games:
    /// recontrole-2026-12-22). This replaces the 1.30 s of the first 10 minutes
    /// (20 December 2026): the 1.22 s median after them mixed several turret counts. The cause on retail's side is not known.
    /// <para>Null where nothing was measured, and the turret keeps its own period: another map, ARAM, and a count seen in fewer than two games
    /// (below 5 on Summoner's Rift, below 4 on Twisted Treeline). The Harrowing rift takes Summoner's Rift's values, as it did before; no game on
    /// it was recorded. A row that changes the turret's attack speed (Fortify) scales the measured time alike.</para>
    /// </summary>
    public static double? RecordedShotPeriod(Entity turret, double period, int standingTurrets)
    {
        if (GameMaps.AramMatch || !IsLaneTurret(turret)) return null;
        var recorded = Data.GameData.Default.Paths.MapId switch
        {
            GameMaps.Normal or GameMaps.Harrowing => SummonersRiftShotPeriod(standingTurrets),
            GameMaps.TwistedTreeline => TwistedTreelineShotPeriod(standingTurrets),
            _ => null,
        };
        return recorded * (period / LaneRecordPeriod);
    }

    /// <summary>The map's turrets still standing, the fountains included; a champion's own turrets (Heimerdinger's) are not the map's.</summary>
    public static int StandingTurrets(IEnumerable<Entity> units) => units.Count(unit =>
        unit is { UnitType: UnitType.Turret, Alive: true } && MapDefinitions.TurretTiers.ContainsKey(unit.Name));

    private static double? SummonersRiftShotPeriod(int standing) => standing switch
    {
        24 => 1.297, 23 => 1.245, 22 => 1.200, 21 => 1.141, 20 => 1.083, 19 => 1.240, 18 => 1.173, 17 => 1.108, 16 => 1.298, 15 => 1.227,
        14 => 1.143, 13 => 1.274, 12 => 1.557, 11 => 1.438, 10 => 1.305, 9 => 1.178, 8 => 1.297, 7 => 1.141, 6 => 1.170, 5 => 0.980,
        _ => null,
    };

    private static double? TwistedTreelineShotPeriod(int standing) => standing switch
    {
        12 => 1.558, 11 => 1.463, 10 => 1.325, 9 => 1.196, 8 => 1.297, 7 => 1.160, 6 => 1.158, 5 => 0.994, 4 => 0.961,
        _ => null,
    };

    /// <summary>The lane turrets' own period (inibins: 1.6 x (1 - 0.25)), the one the recorded turrets had.</summary>
    private const double LaneRecordPeriod = 1.20;
}

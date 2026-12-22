using Amberline.Core;

namespace Amberline.Simulation.Combat;

/// <summary>
/// Patch 150: how long after an attack a turret, a lane minion or a camp monster starts the next one, where Riot's 1.0.0.150/151 replays (62 games
/// with their start, 22 December 2026) show it longer than the record's period. What they do not show keeps its own period: heroes, pets, caster
/// minions (their hits' spread is wider than the difference), the Dragon, Baron Nashor, Vilemaw, and a unit whose attack speed is changed.
/// </summary>
public static class AttackTimer150
{
    /// <summary>
    /// The median time between two hits on one target against the record's period, by unit. Every one is the first multiple of 0.065 s past the
    /// record's: melee 0.845 (10 453 intervals), cannon 1.044 (2 969), super 1.496 (171), YoungLizard 1.494 (6 921), LesserWraith 1.620 (5 384),
    /// wolf 1.556 (3 618), LizardElder 1.625 (1 645), AncientGolem 1.686 (1 579), SmallGolem 1.685 (1 282), Wraith 1.619 (1 200), Golem 1.685
    /// (1 120), GiantWolf 1.495 (988), and the new Twisted Treeline's six camp monsters (599 in 3 games).
    /// </summary>
    private const double UnitStep = 0.065;

    private static readonly HashSet<string> MeasuredMonsters = new(StringComparer.OrdinalIgnoreCase)
    {
        "YoungLizard", "LesserWraith", "wolf", "LizardElder", "AncientGolem", "SmallGolem", "Wraith", "Golem", "GiantWolf",
        "TT_NWolf", "TT_NWolf2", "TT_NWraith", "TT_NWraith2", "TT_NGolem", "TT_NGolem2",
    };

    private const double TurretFrame = 0.0325;
    private const double TurretRecordPeriod = 1.2;

    /// <summary>
    /// Lane turrets: the frames (0.0325 s) between two shots of a 1.2 s turret on one target, by the number of turrets standing on the map, both
    /// teams and the fountains counted (24 on Summoner's Rift, 12 on the Twisted Treeline, 10 in ARAM; the maps agree where they overlap).
    /// 18 201 intervals; index 0 is 6 standing. Each entry is a whole number of rounds over the standing turrets, taken one, two (from 16)
    /// or three (24) a frame. The shot after a change of target follows the same times. Fewer than 6 standing was not recorded: the record's period.
    /// </summary>
    private static readonly double[] TurretFrames =
        [42, 42, 40, 45, 50, 44, 48, 52, 42, 45, 40, 42.5, 45, 47.5, 40, 42, 44, 46, 40];

    private const int FirstTurretCount = 6;

    /// <summary>The time from this attack's start to the next one's, for an attacker whose own period is <paramref name="period"/>.</summary>
    public static double Period(Entity attacker, double period, WorldState world)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(world);
        if (period <= 0.0) return period;
        if (attacker.UnitType == UnitType.Turret)
        {
            if (Math.Abs(period - TurretRecordPeriod) > 1e-6 || !TurretRules.IsLaneTurret(attacker) || !Recorded) return period;
            var standing = Standing(world);
            return standing < FirstTurretCount ? period : TurretFrames[Math.Min(standing - FirstTurretCount, TurretFrames.Length - 1)] * TurretFrame;
        }
        return Measured(attacker) && Math.Abs(attacker.AttackSpeedMod - 1.0) < 1e-6
            ? Math.Ceiling(period / UnitStep - 1e-6) * UnitStep
            : period;
    }

    /// <summary>A lane's melee, cannon or super minion, or a measured camp monster.</summary>
    private static bool Measured(Entity unit) => unit.Kind switch
    {
        EntityKind.Minion => unit.MinionLane is { Length: > 0 } && unit.MinionType != MinionType.Caster,
        EntityKind.Neutral => MeasuredMonsters.Contains(unit.Name),
        _ => false,
    };

    /// <summary>The maps of those replays: Summoner's Rift (its autumn and winter sceneries play its rules), the new Twisted Treeline and the
    /// Proving Grounds' ARAM.</summary>
    private static bool Recorded => Data.GameData.Default.Paths.MapId switch
    {
        GameMaps.Normal or GameMaps.Harrowing or GameMaps.Winter or GameMaps.TwistedTreeline2012 => true,
        GameMaps.Tutorial => GameMaps.AramMatch,
        _ => false,
    };

    private static int Standing(WorldState world)
    {
        var standing = 0;
        foreach (var unit in world.Entities.Values)
            if (unit.UnitType == UnitType.Turret && unit.Alive && MapDefinitions.TurretTiers.ContainsKey(unit.Name)) standing++;
        return standing;
    }
}

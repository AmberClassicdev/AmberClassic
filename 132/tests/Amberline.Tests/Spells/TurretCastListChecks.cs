using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Tests;

/// <summary>The turrets in the target list of a recorded 0xBE (BbChampionModule.ListedInArea, Cone.Units).</summary>
public static partial class ChampionLiveRegressionChecks
{
    /// <summary>
    /// The 0xBE of an area or cone spell whose flags carry <c>AffectTurrets</c>, or no kind at all, lists the turrets it covers: 1 060 of the 1 069 live turrets
    /// inside the recorded areas are listed and one of 141 just outside; the script still hits none of them.
    /// </summary>
    [Check("spells-area-and-cone-casts-list-the-turrets-they-cover")]
    public static void CastsListTurrets()
    {
        // Raise Morale: 1500 around Gangplank, no Affect flag.
        using (var match = new Match("Gangplank", Team.Order))
        {
            var turret = LaneTurret(match, Team.Chaos);
            match.Hero(0).Position = new Position2(turret.Position.X - 1000.0, turret.Position.Z);
            match.Cast(0, 2, match.Hero(0));
            var cast = WireCastOf(match, 0, "RaiseMorale");
            var covered = Turrets(match).Where(unit => TurretApart(unit.Position, match.Hero(0).Position) <= 1490.0).Select(unit => unit.NetId).ToArray();
            var outside = Turrets(match).Where(unit => TurretApart(unit.Position, match.Hero(0).Position) > 1510.0).Select(unit => unit.NetId).ToArray();
            TestAssert.True(cast is not null && covered.Contains(turret.NetId) && covered.All(cast.Targets.Contains), "Raise Morale lists the turrets in its circle");
            TestAssert.False(outside.Any(cast!.Targets.Contains), "and none outside");
        }
        // Volley: a turret 65 beyond the cone's side is out (listed up to 65 in 322 recorded casts, absent from 65 on), and it takes no damage.
        foreach (var (across, listed) in new[] { (0.0, true), (55.0, true), (75.0, false) })
        {
            using var match = new Match("Ashe", Team.Order);
            var turret = LaneTurret(match, Team.Chaos);
            var spell = Amberline.Data.GameData.Default.Spell("Volley");
            var half = spell.Raw[0x8a05f8b9].AsDouble() * Math.PI / 180.0;
            // The aim is turned so that the turret, 600 away, lies "across" units beyond the side plane (0: dead ahead).
            var turn = across == 0.0 ? 0.0 : half + Math.Asin(across / 600.0);
            match.Hero(0).Position = new Position2(turret.Position.X - 600.0, turret.Position.Z);
            var aim = new Position2(match.Hero(0).Position.X + 500.0 * Math.Cos(turn), match.Hero(0).Position.Z + 500.0 * Math.Sin(turn));
            var health = turret.Health;
            match.CastDirected(0, 1, match.Hero(0).Position, aim);
            var cast = WireCastOf(match, 0, "Volley");
            TestAssert.True(cast is not null, "Volley is announced");
            TestAssert.Equal(listed, cast!.Targets.Contains(turret.NetId), $"Volley, the turret {across:0} beyond the side");
            for (var step = 0; step < 60; step++) match.Runtime.Tick(1.0 / 30.0);
            TestAssert.Equal(health, turret.Health, "Volley does not damage the turret");
        }
    }

    private static IEnumerable<Entity> Turrets(Match match) =>
        match.Runtime.World.Entities.Values.Where(unit => unit.UnitType == UnitType.Turret && unit.Alive);

    // The enemy team's outermost turret: the nearest to the map's centre.
    private static Entity LaneTurret(Match match, Team team) =>
        Turrets(match).Where(unit => unit.Team == team).MinBy(unit => TurretApart(unit.Position, new Position2(7000, 7000)))!;

    private static double TurretApart(Position2 first, Position2 second) =>
        Math.Sqrt((first.X - second.X) * (first.X - second.X) + (first.Z - second.Z) * (first.Z - second.Z));
}

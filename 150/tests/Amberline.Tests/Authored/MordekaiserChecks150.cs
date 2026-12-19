using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;
using Amberline.Simulation.Pets;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL, port 150: Mordekaiser's Children of the Grave after 1.0.0.141 (the ghost is ordered by a recast, MordekaiserCotGGuide;
/// 150/scripts/Spells/MordekaiserCotGGuide.lua and Patches MordekaiserCOTGRevive, MordekaiserCOTGPetBuff2, MordekaiserCOTGSelf) and 1.0.0.143
/// ("Children of the Grave's initial damage now correctly draws turret aggro"). Sources: the patch notes V1.0.0.141 and V1.0.0.143 on the
/// League of Legends wiki.
/// </summary>
public static class MordekaiserChecks150
{
    private static Match Arena()
    {
        var match = new Match("Mordekaiser", foeChampion: "Ezreal");
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7300, 7000);
        match.FarFoe.Position = new Position2(12000, 12000);
        match.Refill();
        match.Advance(0.3);
        return match;
    }

    /// <summary>The curse kills the foe (it is left a few points of health) and the ghost rises; answers the ghost.</summary>
    private static Entity RaiseGhost(Match match)
    {
        TestAssert.True(match.Cast(3, match.Foe), "Children of the Grave is cast on the foe");
        match.Advance(0.4);
        match.Foe.Health = 3.0;
        Entity? ghost = null;
        for (var step = 0; step < 150 && ghost is null; step++)
        {
            match.Advance(Step);
            ghost = match.Runtime.World.Entities.Values.FirstOrDefault(unit => unit.Alive && unit.PetState is { Kind: CloneKind.MordekaiserGhost });
        }
        TestAssert.False(match.Foe.Alive, "the curse killed the foe");
        TestAssert.True(ghost is not null, "the foe's ghost rose");
        match.Advance(0.3);
        return ghost!;
    }

    [Check("authored150.mordekaiser-recast-orders-the-ghost")]
    public static void RecastOrdersTheGhost()
    {
        using var match = Arena();
        var castAt = match.Now;
        var ghost = RaiseGhost(match);
        TestAssert.Equal("MordekaiserCotGGuide", match.Module.SpellName(match.Hero, 3), "while the ghost lives the R slot holds the guide");
        TestAssert.True(match.Hero.SpellCooldowns[3] == 0.0, "and the guide casts at once");

        var point = ghost.Position + new Position2(0.0, 700.0);
        var before = Distance(ghost.Position, point);
        TestAssert.True(match.Cast(3, at: point), "the guide is cast at a point");
        match.Advance(1.2);
        TestAssert.True(Distance(ghost.Position, point) < before - 200.0,
            $"the ghost walks to the point ({before:F0} away before, {Distance(ghost.Position, point):F0} after 1.2 s)");

        match.FarFoe.Position = ghost.Position + new Position2(400.0, 0.0);
        match.Advance(0.1);
        TestAssert.True(match.Cast(3, at: match.FarFoe.Position + new Position2(60.0, 0.0)), "the guide is cast 60 from an enemy");
        match.Advance(0.5);
        TestAssert.Equal(match.FarFoe.NetId, ghost.AttackTarget, "the ghost attacks the enemy nearest the point");

        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "the guide runs without a script failure: " +
            string.Join(" | ", match.Module.ScriptFailures.Select(f => $"{f.Script}/{f.Hook}/{f.BlockPath}: {f.Message}")));
        match.Advance(2.0);
        TestAssert.False(match.Runtime.World.Entities.Values.Any(unit => unit.Alive && unit.Name == "GuideMarker"), "the point's marker is gone after a second");
        match.Advance(29.0);
        TestAssert.False(ghost.Alive, "the ghost ends after 30 s");
        TestAssert.Equal("MordekaiserChildrenOfTheGrave", match.Module.SpellName(match.Hero, 3), "the R slot is Children of the Grave again");
        var cooldown = GameData.Default.Spell("MordekaiserChildrenOfTheGrave", 3).Cooldowns[0];
        var expected = cooldown - (match.Now - castAt);
        TestAssert.True(Math.Abs(match.Hero.SpellCooldowns[3] - expected) < 1.0,
            $"with the R cooldown that was left: {match.Hero.SpellCooldowns[3]:F2} s, about {expected:F2} s expected ({cooldown} s from the cast)");
    }

    [Check("authored150.mordekaiser-children-of-the-grave-draws-turret-aggro")]
    public static void CurseDrawsTurretAggro()
    {
        using var match = Arena();
        var turret = match.ChaosLaneTurret;
        match.Foe.Position = turret.Position + new Position2(250.0, 0.0);
        match.Hero.Position = turret.Position + new Position2(650.0, 0.0);
        var minion = LaneMinion(match, turret.Position + new Position2(0.0, 300.0), Team.Order);
        match.Advance(1.0);
        TestAssert.Equal(minion.NetId, turret.AttackTarget, "the turret shoots the minion first");
        TestAssert.True(match.Cast(3, match.Foe), "Children of the Grave is cast on the champion under the turret");
        match.Advance(0.6);
        TestAssert.Equal(match.Hero.NetId, turret.AttackTarget, "the curse's first damage turns the turret on Mordekaiser");
    }

    private static double Distance(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
}

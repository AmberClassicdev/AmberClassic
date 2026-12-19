using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;
using Amberline.Simulation.Pets;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL, port 150: Annie's Tibbers guide of 1.0.0.141 ("Reactivating the ability while Tibbers is active now allows you to control your
/// pet, similar to Alt+Right Clicking"; patch notes V1.0.0.141): Spells/InfernalGuardianGuide.lua, Patches/InfernalGuardianBurning.lua and
/// Patches/InfernalGuardianTimer.lua. The same steps as Shaco's and Yorick's guides (PetGuideChecks150).
/// </summary>
public static class AnnieTibbersGuideChecks150
{
    private static double Distance(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    [Check("authored150.annie-tibbers-recast-orders-tibbers")]
    public static void AnnieRecastOrdersTibbers()
    {
        using var match = new Match("Annie");
        match.Learn(1);
        match.Hero.Level = 6;
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(9500, 9500);
        match.FarFoe.Position = new Position2(12000, 12000);
        match.Refill();
        match.Advance(0.3);
        var castAt = match.Now;
        TestAssert.True(match.Cast(3, at: new Position2(7200, 7000)), "Summon: Tibbers");
        Entity? pet = null;
        for (var step = 0; step < 90 && pet is null; step++)
        {
            match.Advance(Step);
            pet = match.Runtime.World.Entities.Values.FirstOrDefault(unit => unit.Alive && unit.PetState?.Kind == CloneKind.Tibbers && unit.OwnerNetId == match.Hero.NetId);
        }
        TestAssert.True(pet is not null, "Tibbers stands");
        match.Advance(0.3);
        TestAssert.Equal("InfernalGuardianGuide", match.Module.SpellName(match.Hero, 3), "while Tibbers lives the R slot holds the guide");
        TestAssert.True(match.Hero.SpellCooldowns[3] == 0.0, "and the guide casts at once");

        var point = pet!.Position + new Position2(0.0, 700.0);
        var before = Distance(pet.Position, point);
        TestAssert.True(match.Cast(3, at: point), "the guide is cast at a point");
        match.Advance(1.2);
        TestAssert.True(Distance(pet.Position, point) < before - 200.0,
            $"Tibbers walks to the point ({before:F0} away before, {Distance(pet.Position, point):F0} after 1.2 s)");

        match.FarFoe.Position = pet.Position + new Position2(400.0, 0.0);
        match.Advance(0.1);
        TestAssert.True(match.Cast(3, at: match.FarFoe.Position + new Position2(60.0, 0.0)), "the guide is cast 60 from an enemy");
        match.Advance(0.5);
        TestAssert.Equal(match.FarFoe.NetId, pet.AttackTarget, "Tibbers attacks the enemy nearest the point");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure: " +
            string.Join(" | ", match.Module.ScriptFailures.Select(f => $"{f.Script}/{f.Hook}/{f.BlockPath}: {f.Message}")));

        match.Runtime.Combat.Kill(pet, match.FarFoe.NetId);
        match.Advance(0.3);
        TestAssert.Equal("InfernalGuardian", match.Module.SpellName(match.Hero, 3), "once Tibbers dies the R slot holds Summon: Tibbers again");
        TestAssert.True(Buff(match.Hero, "InfernalGuardianTimer") is null, "and the toggle buff ends with him");
        var cooldown = GameData.Default.Spell("InfernalGuardian", 3).Cooldowns[match.Hero.SpellRanks[3] - 1];
        var expected = cooldown - (match.Now - castAt);
        TestAssert.True(Math.Abs(match.Hero.SpellCooldowns[3] - expected) < 1.0,
            $"with the R cooldown that was left: {match.Hero.SpellCooldowns[3]:F2} s, about {expected:F2} s expected ({cooldown} s from the cast)");
    }
}

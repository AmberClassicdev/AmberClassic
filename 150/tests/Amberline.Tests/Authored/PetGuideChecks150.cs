using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;
using Amberline.Simulation.Pets;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL, port 150: the pet guides of 1.0.0.141 for Shaco (HallucinateGuide, Patches/HallucinateFull) and Yorick (YorickReviveAllyGuide,
/// Patches/YorickRAPetBuff2): "Reactivating the spell while the clone/ghoul is active now allows you to control your pet, similar to Alt+Right
/// Clicking" (patch notes V1.0.0.141, League of Legends wiki). Mordekaiser's is in MordekaiserChecks150.
/// </summary>
public static class PetGuideChecks150
{
    private static double Distance(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    /// <summary>The R slot holds the guide while the pet lives, the guide walks the pet and sets it on an enemy, and the R comes back with its cooldown.</summary>
    private static void GuideDrivesThePet(Match match, CloneKind kind, string ultimate, string guide, double castAt, bool? copiesYorick = null)
    {
        Entity? pet = null;
        for (var step = 0; step < 90 && pet is null; step++)
        {
            match.Advance(Step);
            pet = match.Runtime.World.Entities.Values.FirstOrDefault(unit => unit.Alive && unit.PetState?.Kind == kind && unit.OwnerNetId == match.Hero.NetId);
        }
        TestAssert.True(pet is not null, $"the {kind} stands");
        match.Advance(0.3);
        if (copiesYorick == false)
            TestAssert.False(pet!.Buffs.Any(buff => buff.Name == "YorickUnholySymbiosis"), "a revenant that copies another champion has no YorickUnholySymbiosis");
        TestAssert.Equal(guide, match.Module.SpellName(match.Hero, 3), "while the pet lives the R slot holds the guide");
        TestAssert.True(match.Hero.SpellCooldowns[3] == 0.0, "and the guide casts at once");

        var point = pet!.Position + new Position2(0.0, 700.0);
        var before = Distance(pet.Position, point);
        TestAssert.True(match.Cast(3, at: point), "the guide is cast at a point");
        match.Advance(1.2);
        TestAssert.True(Distance(pet.Position, point) < before - 200.0,
            $"the pet walks to the point ({before:F0} away before, {Distance(pet.Position, point):F0} after 1.2 s)");

        // Pet.luaobj marks the ordered pet: Riot's 150 server sent PetCommandParticle on the pet, type byte 21, with the pet itself in the
        // caster field for a walk (39 of the 106 adds in the 150/151 replays). The pet is not feared by it.
        var mark = pet.Buffs.FirstOrDefault(buff => buff.Name == "PetCommandParticle");
        TestAssert.True(mark is not null, "the walk order marks the pet with PetCommandParticle");
        TestAssert.Equal(pet.NetId, mark!.CasterNetId, "a walk names the pet itself in the mark's caster field");
        TestAssert.Equal((byte)21, mark.Payload.WireBuffType ?? 0, "the mark's add carries type 21");
        TestAssert.True(mark.Type != Amberline.Core.Buffs.BuffType.Fear, "and the server does not hold it as a fear");

        match.FarFoe.Position = pet.Position + new Position2(400.0, 0.0);
        match.Advance(0.1);
        TestAssert.True(match.Cast(3, at: match.FarFoe.Position + new Position2(60.0, 0.0)), "the guide is cast 60 from an enemy");
        match.Advance(0.5);
        TestAssert.Equal(match.FarFoe.NetId, pet.AttackTarget, "the pet attacks the enemy nearest the point");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure: " +
            string.Join(" | ", match.Module.ScriptFailures.Select(f => $"{f.Script}/{f.Hook}/{f.BlockPath}: {f.Message}")));

        for (var step = 0; step < 30 * 25 && pet.Alive; step++) match.Advance(Step);
        TestAssert.False(pet.Alive, "the pet ends");
        match.Advance(0.2);
        TestAssert.Equal(ultimate, match.Module.SpellName(match.Hero, 3), "the R slot holds the ultimate again");
        var cooldown = GameData.Default.Spell(ultimate, 3).Cooldowns[match.Hero.SpellRanks[3] - 1];
        var expected = cooldown - (match.Now - castAt);
        TestAssert.True(Math.Abs(match.Hero.SpellCooldowns[3] - expected) < 1.0,
            $"with the R cooldown that was left: {match.Hero.SpellCooldowns[3]:F2} s, about {expected:F2} s expected ({cooldown} s from the cast)");
    }

    [Check("authored150.shaco-hallucinate-recast-orders-the-clone")]
    public static void ShacoRecastOrdersTheClone()
    {
        using var match = new Match("Shaco");
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(9500, 9500);
        match.FarFoe.Position = new Position2(12000, 12000);
        match.Refill();
        match.Advance(0.3);
        var castAt = match.Now;
        TestAssert.True(match.Cast(3), "Hallucinate");
        GuideDrivesThePet(match, CloneKind.ShacoClone, "HallucinateFull", "HallucinateGuide", castAt);
    }

    [Check("authored150.yorick-omen-of-death-recast-orders-the-revenant")]
    public static void YorickRecastOrdersTheRevenant()
    {
        using var match = new Match("Yorick");
        match.Hero.Level = 11;
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Ally.Position = new Position2(7200, 7000);
        match.Foe.Position = new Position2(9500, 9500);
        match.FarFoe.Position = new Position2(12000, 12000);
        match.Refill();
        match.Advance(0.3);
        var castAt = match.Now;
        TestAssert.True(match.Cast(3, match.Ally), "Omen of Death on the ally");
        GuideDrivesThePet(match, CloneKind.YorickRevenant, "YorickReviveAlly", "YorickReviveAllyGuide", castAt, copiesYorick: false);
    }

    /// <summary>
    /// Riot's 150 server (replay 14aa, 29 October 2012): the revenant of Yorick himself carries YorickUnholySymbiosis cast by the revenant
    /// (8 revives of 8), the revenant of Sivir carries SivirPassive and no YorickUnholySymbiosis. The buff is the copied champion's passive.
    /// </summary>
    [Check("authored150.yorick-revenant-of-yorick-carries-his-passive-from-itself")]
    public static void YorickRevenantOfYorickCarriesHisPassive()
    {
        using var match = new Match("Yorick");
        match.Hero.Level = 11;
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Ally.Position = new Position2(9000, 7000);
        match.Foe.Position = new Position2(9500, 9500);
        match.FarFoe.Position = new Position2(12000, 12000);
        match.Refill();
        match.Advance(0.3);
        TestAssert.True(match.Cast(3, match.Hero), "Omen of Death on Yorick");
        Entity? pet = null;
        for (var step = 0; step < 90 && pet is null; step++)
        {
            match.Advance(Step);
            pet = match.Runtime.World.Entities.Values.FirstOrDefault(unit => unit.Alive && unit.PetState?.Kind == CloneKind.YorickRevenant);
        }
        TestAssert.True(pet is not null, "the revenant stands");
        var passive = pet!.Buffs.FirstOrDefault(buff => buff.Name == "YorickUnholySymbiosis");
        TestAssert.True(passive is not null, "a revenant that copies Yorick carries YorickUnholySymbiosis");
        TestAssert.Equal(pet.NetId, passive!.CasterNetId, "cast by the revenant itself");
    }
}

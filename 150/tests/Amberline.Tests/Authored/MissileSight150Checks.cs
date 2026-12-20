using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: a missile whose record carries <c>SpellData*MissilePerceptionBubbleRadius</c> gives its caster's team sight around it while
/// it flies (Amberline.Simulation.Spells.MissileSight150). The client makes that bubble itself (obj_SpellMissile::InitializePerceptionBubble,
/// 1.0.0.150 executable 0x8fd8ec: radius from the record, flags = the record's MissilePerceptionBubbleRevealsStealth | IsUnit); the server
/// side is the team's sight of the units the missile passes.
/// </summary>
public static class MissileSight150Checks
{
    [Check("authored150.missile-sight-records-are-the-nine-of-the-150-client")]
    public static void Records()
    {
        var expected = new (string Spell, double Radius)[]
        {
            ("AsheSpiritOfTheHawk", 1500), ("AsheSpiritOfTheHawkCast", 1400), ("CaitlynAceintheHoleMissile", 1500), ("DravenR", 650),
            ("DravenRCast", 650), ("EnchantedCrystalArrow", 750), ("EzrealTrueshotBarrage", 650), ("LuxLightStrikeKugel", 750),
            ("ViktorDeathRayFixMissile", 750),
        };
        var sight = new Amberline.Simulation.Spells.MissileSight150(new WorldState(), GameData.Default);
        foreach (var (spell, radius) in expected) TestAssert.Near(radius, sight.RadiusOf(spell), 1e-9, $"{spell}.inibin MissilePerceptionBubbleRadius");
        TestAssert.Near(0.0, sight.RadiusOf("Volley"), 1e-9, "Volley has none");
        TestAssert.Near(0.0, sight.RadiusOf("NoSuchSpell150"), 1e-9, "a name without a record has none");
    }

    [Check("authored150.enchanted-crystal-arrow-shows-what-it-flies-past")]
    public static void ArrowShowsWhatItPasses()
    {
        using var match = new Match("Ashe");
        match.Learn(1);
        match.Refill();
        var hero = match.Hero;
        match.Ally.Position = hero.Position;
        match.FarFoe.Position = new Position2(hero.Position.X - 6000.0, hero.Position.Z);
        // Up the middle lane (the diagonal), 2500 along the arrow's line and 300 beside it: outside every unit's sight and the arrow's
        // width, inside its 750 of sight.
        var along = 2500.0 / Math.Sqrt(2.0);
        var beside = 300.0 / Math.Sqrt(2.0);
        match.Foe.Position = new Position2(hero.Position.X + along + beside, hero.Position.Z + along - beside);
        match.Advance(0.3);
        var sees = match.Runtime.Spells.TeamSpotSight!;
        TestAssert.False(sees(hero.Team, match.Foe), "before the cast her team does not see the spot 2500 away");
        var health = match.Foe.Health;
        TestAssert.True(match.Cast(3, at: new Position2(hero.Position.X + 3000.0, hero.Position.Z + 3000.0)), "Enchanted Crystal Arrow is cast up the lane");
        double? first = null, last = null;
        for (var step = 0; step < 120; step++)
        {
            match.Advance(0.05);
            if (!sees(hero.Team, match.Foe)) continue;
            first ??= match.Now;
            last = match.Now;
        }
        TestAssert.True(first is not null, "the arrow in flight shows her team the spot it passes within 750");
        TestAssert.False(sees(hero.Team, match.Foe), "once the arrow is past, the spot is dark again");
        // 1375 units of the line are within 750 of a spot 300 beside it (2 x sqrt(750^2 - 300^2)): at the arrow's 1600 that is 0.86 s.
        TestAssert.Near(0.86, last!.Value - first!.Value, 0.15, $"seen for the time the arrow takes to pass ({last.Value - first.Value:0.00} s)");
        TestAssert.Near(health, match.Foe.Health, 1.0, "the arrow did not hit the unit beside its line");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }
}

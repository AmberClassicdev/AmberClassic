using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Data;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Tests;

// 1.0.0.150: where a line missile meets a unit and how large a unit is, both measured on Riot's 150 and 151 replays (LineContact, HitRadius).
public static class HitRadiusChecks
{
    private const double Width = 60.0;

    private static Entity Unit(uint id, double x, double z, double radius = 65.0) =>
        new() { NetId = id, UnitType = UnitType.Hero, CombatRadius = radius, Position = new Position2(x, z) };

    private static string Met(LineContact line, double from, double to, params Entity[] units) =>
        string.Join(",", line.Met(units, new Position2(from, 0), new Position2(to, 0), Width, _ => true).Select(met => met.Unit.NetId));

    [Check("combat.p150-line-meets-a-unit-as-its-head-passes-the-centre")]
    public static void LineMeetsAUnitAsItsHeadPassesTheCentre()
    {
        var target = Unit(1, 100, 0);
        var line = new LineContact();
        TestAssert.Equal("", Met(line, 0, 60, target), "the head is 40 short of the centre, inside the unit's body");
        TestAssert.Equal("1", Met(line, 60, 120, target), "the head passes the centre");
        TestAssert.Equal("", Met(line, 120, 180, target), "the unit is behind the step");
        TestAssert.Equal("", Met(new LineContact(), 0, 60, Unit(1, -10, 0)), "a unit behind the start is not met");

        TestAssert.Equal("1", Met(new LineContact(), 0, 120, Unit(1, 100, Width + 65)), "LineWidth plus the radius across the line");
        TestAssert.Equal("", Met(new LineContact(), 0, 120, Unit(1, 100, Width + 66)), "one unit further is clear");
        TestAssert.Equal("2,1", Met(new LineContact(), 0, 120, Unit(1, 100, 0), Unit(2, 50, 90)), "in the order the head reaches them");
    }

    [Check("combat.p150-line-does-not-skip-a-unit-walking-into-it")]
    public static void LineDoesNotSkipAUnitWalkingIntoIt()
    {
        var walker = Unit(1, 65, 0);
        var line = new LineContact();
        TestAssert.Equal("", Met(line, 0, 60, walker), "still ahead of the head");
        walker.Position = new Position2(52, 0);
        TestAssert.Equal("1", Met(line, 60, 120, walker), "it walked behind the head's last point between the two steps");

        var blink = Unit(2, 65, 0);
        line = new LineContact();
        Met(line, 0, 60, blink);
        blink.Position = new Position2(-300, 0);
        TestAssert.Equal("", Met(line, 60, 120, blink), "a blink past the missile is not a contact");
    }

    [Check("combat.p150-line-that-turns-back-does-not-meet-a-unit-past-its-end")]
    public static void LineThatTurnsBackDoesNotMeetAUnitPastItsEnd()
    {
        foreach (var beyond in new[] { 5.0, 30.0, 45.0 })
        {
            var line = new LineContact();
            TestAssert.Equal("", Met(line, 0, 60, Unit(1, 60 + beyond, 0)), "past the end of the way out");
            line.Turn();
            TestAssert.Equal("", Met(line, 60, 0, Unit(1, 60 + beyond, 0)), $"{beyond} past the end, on the way back");
        }
    }

    [Check("combat.p150-mystic-shot-stops-at-its-range")]
    public static void MysticShotStopsAtItsRange()
    {
        var range = GameData.Default.Spell("EzrealMysticShotMissile").LineRangeAt(1);
        foreach (var (beyond, hit) in new[] { (-10.0, true), (20.0, false), (100.0, false) })
        {
            using var match = new BbSorakaChecks.Match();
            var ezreal = match.FarFoe;
            var target = match.Soraka;
            match.Ally.Position = new Position2(3000, 3000);
            match.Foe.Position = new Position2(3000, 3500);
            ezreal.Position = new Position2(7000, 7000);
            target.Position = new Position2(7000 + range + beyond, 7000);
            ezreal.SpellRanks[0] = 1;
            var before = target.Health;
            TestAssert.True(match.Cast(0, target, ezreal), "Mystic Shot casts");
            match.Advance(1.5);
            TestAssert.Equal(hit, target.Health < before - 1.0, $"target centre {beyond} past the range {range}");
        }
    }

    [Check("combat.p150-a-unit-is-as-large-as-its-scale-and-its-form")]
    public static void AUnitIsAsLargeAsItsScaleAndItsForm()
    {
        using var match = new BbSorakaChecks.Match("Shyvana", "Chogath");
        var (shyvana, chogath, soraka) = (match.Ally, match.Foe, match.Soraka);
        TestAssert.Near(80.0, HitRadius.Of(chogath), 1e-6, "Cho'Gath's record");
        match.Runtime.Spells.Buffs.Add(chogath, "HitRadiusScale", BuffType.Internal, 5.0, chogath.NetId, new BuffPayload { ScaleSkinCoef = 0.66 },
            canMitigateDuration: false);
        TestAssert.Near(80.0 * 1.66, HitRadius.Of(chogath), 1e-3, "six Feasts");
        TestAssert.Near(soraka.AttackRange + 65.0 + 80.0 * 1.66, CombatService.AttackReach(soraka, chogath), 1e-3, "he is reached from further");
        TestAssert.Near(chogath.AttackRange + 65.0 + 80.0 * 1.66, CombatService.AttackReach(chogath, soraka), 1e-3, "and reaches further");

        TestAssert.Near(50.0, HitRadius.Of(shyvana), 1e-6, "Shyvana's record");
        var dragon = GameData.Default.Champion("ShyvanaDragon").CombatRadius;
        shyvana.ScriptCharacterData = new ScriptCharacterLayer(1, "ShyvanaDragon", OverrideSpells: false, dragon);
        TestAssert.Near(80.0, HitRadius.Of(shyvana), 1e-6, "the dragon's record, on a layer without its spells");
        shyvana.ScriptCharacterData = null;
        TestAssert.Near(50.0, HitRadius.Of(shyvana), 1e-6, "her own again");
    }
}

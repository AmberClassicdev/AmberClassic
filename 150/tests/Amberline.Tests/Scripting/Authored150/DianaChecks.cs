using Amberline.Core;
using Amberline.Simulation.Spells.Bb;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: Diana plays from the scripts written for 150 (150/scripts; NOT RETAIL, the 150 client ships her scripts with their PreLoad only).
/// The figures are the 150 inibin numbers the scripts read at run time (DianaArc, DianaOrbs, DianaVortex, DianaTeleport).
/// </summary>
public static class Authored150DianaChecks
{
    private static Match Arena(int rank = 5)
    {
        var match = new Match("Diana", foeChampion: "Ezreal");
        match.Learn(rank);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7600, 7000);
        match.Refill();
        return match;
    }

    private static double Dist(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    private static string Hits(Match match) => string.Join(" | ", match.Log.Hits);

    [Check("scripting.authored150-diana-closure-loads")]
    public static void ClosureLoads()
    {
        var module = new BbChampionModule("Diana");
        foreach (var name in new[] { "CharScriptDiana", "DianaArc", "DianaArcThrow", "DianaOrbs", "DianaOrbsMissile", "DianaShield", "DianaVortex",
                     "DianaVortexStun", "DianaArcSlow", "DianaTeleport", "DianaTeleportMarker", "DianaPassive", "DianaMoonlight" })
            TestAssert.True(module.ScriptNames.Contains(name, StringComparer.OrdinalIgnoreCase), $"{name} is in the closure");
    }

    [Check("scripting.authored150-diana-crescent-strike-hits-at-the-end-and-lights-moonlight")]
    public static void CrescentStrike()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(0, match.Foe), "Crescent Strike casts at the foe 600 away");
        match.Advance(2.0);
        var hits = HitsOn(match, "Foe");
        TestAssert.Equal(1, hits.Count, $"the bolt strikes the foe once ({Hits(match)})");
        TestAssert.Near(230, hits[0].Raw, 1.0, "230 at rank 5, no ability power");
        TestAssert.True(Buff(match.Foe, "DianaMoonlight") is not null, "the foe is lit by Moonlight");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-diana-pale-cascade-shields-and-bursts")]
    public static void PaleCascade()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7150, 7000);
        TestAssert.True(match.Cast(1, match.Hero), "Pale Cascade casts");
        match.Advance(0.2);
        TestAssert.True(Buff(match.Hero, "DianaShield") is not null, "Diana is shielded");
        match.Advance(3.5);
        var hits = HitsOn(match, "Foe");
        TestAssert.True(hits.Count >= 1, $"an orb bursts on the foe beside her ({Hits(match)})");
        TestAssert.Near(76, hits[0].Raw, 1.0, "an orb deals 76 at rank 5");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-diana-moonfall-pulls-and-slows")]
    public static void Moonfall()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7400, 7000);
        TestAssert.True(match.Cast(2, match.Hero), "Moonfall casts");
        match.Advance(1.0);
        TestAssert.True(Dist(match.Hero.Position, match.Foe.Position) < 250, $"the foe is pulled in ({Dist(match.Hero.Position, match.Foe.Position):0})");
        TestAssert.True(Buff(match.Foe, "DianaArcSlow") is not null, "then slowed");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-diana-lunar-rush-dashes-and-resets-on-moonlight")]
    public static void LunarRush()
    {
        using var match = Arena(rank: 3);
        TestAssert.True(match.Cast(0, match.Foe), "Crescent Strike lights the foe");
        match.Advance(1.5);
        match.Refill();
        TestAssert.True(match.Cast(3, match.Foe), "Lunar Rush casts on the foe");
        match.Advance(1.5);
        TestAssert.True(Dist(match.Hero.Position, match.Foe.Position) < 250, $"Diana reached the foe ({Dist(match.Hero.Position, match.Foe.Position):0})");
        TestAssert.True(HitsOn(match, "Foe").Any(hit => Math.Abs(hit.Raw - 220) < 1.0), $"Lunar Rush deals 220 at rank 3 ({Hits(match)})");
        TestAssert.True(match.Hero.SpellCooldowns[3] <= 0.0, $"Moonlight refreshed the cooldown ({match.Hero.SpellCooldowns[3]})");
        TestAssert.True(Buff(match.Foe, "DianaMoonlight") is null, "Moonlight is consumed");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-diana-moonsilver-blade-cleaves-every-third-strike")]
    public static void MoonsilverBlade()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7100, 7000);
        match.Hero.HeroAutoAcquire = true;
        match.Advance(5.0);
        TestAssert.True(HitsOn(match, "Foe").Any(hit => hit.Kind == "Proc" || Math.Abs(hit.Raw - 20) < 0.5), $"a third strike cleaves for 20 at level 1 ({Hits(match)})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }
}

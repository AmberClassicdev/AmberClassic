using System.Globalization;
using Amberline.Core;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150, Orianna: W and R can be cast in the last 0.2 s of the ball's flight and take effect where the ball comes down (Riot's replays, quoted
/// in 150/scripts/Patches/OrianaIzuna.lua). Q and E stay sealed until the landing.
/// </summary>
public static class OriannaBallInFlightChecks150
{
    private static Match Ready(double distance)
    {
        var match = new Match("Orianna", foeChampion: "Annie");
        match.Hero.Level = 9;
        match.Learn(3);
        match.Foe.MaxHealth = match.Foe.Health = 50000.0;
        match.Foe.Position = new Position2(match.Hero.Position.X + distance, match.Hero.Position.Z);
        match.Runtime.HeroStats.Refresh(match.Hero, push: false);
        match.Hero.Mana = 1000;
        match.Advance(0.5);
        return match;
    }

    private static bool Free(Match match, int slot) => match.Runtime.Spells.CanUseSpell(match.Hero, slot, match.Now).Allowed;

    private static bool Sealed(Match match, int slot) => match.Hero.SpellSeals.IsSealed(false, slot);

    private static bool Has(Entity unit, string name) =>
        unit.Buffs.Any(buff => string.Equals(buff.Name, name, StringComparison.OrdinalIgnoreCase));

    [Check("orianna.w-and-r-come-back-a-fifth-of-a-second-before-the-ball-lands")]
    public static void SealsLiftBeforeTheLanding()
    {
        foreach (var distance in new[] { 500.0, 650.0, 800.0 })
        {
            using var match = Ready(distance);
            TestAssert.True(match.Cast(0, null, at: match.Foe.Position), "Q is cast");
            double? opened = null, landed = null;
            for (var i = 0; i < 40 && landed is null; i++)
            {
                match.Advance(Step);
                var at = i * Step;
                if (!Sealed(match, 0)) landed = at;
                else if (opened is null && !Sealed(match, 1))
                {
                    opened = at;
                    TestAssert.True(!Sealed(match, 3) && Sealed(match, 2), "R comes back with W; E stays sealed until the landing");
                }
            }
            TestAssert.True(opened is not null && landed is not null, $"{distance}: W opened {opened}, the ball landed {landed}");
            var lead = landed!.Value - opened!.Value;
            TestAssert.True(lead > 0.16 && lead < 0.24,
                string.Create(CultureInfo.InvariantCulture, $"{distance}: W and R came back {lead * 1000:0} ms before the landing"));
        }
    }

    [Check("orianna.w-in-flight-hits-at-once-where-the-ball-lands")]
    public static void DissonanceInFlight()
    {
        using var match = Ready(700.0);
        TestAssert.True(match.Cast(0, null, at: match.Foe.Position), "Q is cast");
        for (var i = 0; i < 40 && !Free(match, 1); i++) match.Advance(Step);
        TestAssert.True(Sealed(match, 0), "the ball still flies");
        var before = match.Foe.Health;
        TestAssert.True(match.Cast(1, null, at: match.Hero.Position), "W is accepted in flight");
        match.Advance(Step);
        TestAssert.True(Sealed(match, 0), "the ball still flies when W has hit");
        TestAssert.True(match.Foe.Health < before - 50.0 && Has(match.Foe, "OrianaSlow"), "W hits and slows at the landing point at once");
        before = match.Foe.Health;
        match.Advance(0.4);
        TestAssert.True(match.Foe.Health < before - 50.0 && !Sealed(match, 0), "Q still hits when the ball arrives, and the seals end");
    }

    [Check("orianna.r-in-flight-goes-off-where-the-ball-lands")]
    public static void ShockwaveInFlight()
    {
        using var match = Ready(700.0);
        match.Foe.Position = new Position2(match.Hero.Position.X + 700.0, match.Hero.Position.Z + 300.0);
        TestAssert.True(match.Cast(0, null, at: new Position2(match.Hero.Position.X + 700.0, match.Hero.Position.Z)), "Q is cast");
        for (var i = 0; i < 40 && !Free(match, 3); i++) match.Advance(Step);
        TestAssert.True(Sealed(match, 0), "the ball still flies");
        var before = match.Foe.Health;
        TestAssert.True(match.Cast(3, null, at: match.Hero.Position), "R is accepted in flight");
        match.Advance(0.4);
        TestAssert.Near(before, match.Foe.Health, 20.0, "nothing before the cast frame");
        match.Advance(0.3);
        TestAssert.True(match.Foe.Health < before - 100.0, "R hits a unit 300 from the landing point, 760 from Orianna");
    }

    [Check("orianna.w-while-e-flies-hits-around-the-unit-the-ball-goes-to")]
    public static void DissonanceDuringRedact()
    {
        using var match = Ready(200.0);
        TestAssert.True(match.Cast(0, null, at: new Position2(match.Hero.Position.X - 800.0, match.Hero.Position.Z)), "Q sends the ball away from the foe");
        for (var i = 0; i < 40 && (i == 0 || Sealed(match, 0)); i++) match.Advance(Step);
        TestAssert.True(match.Cast(2, match.Hero), "E calls the ball back to Orianna");
        match.Advance(Step);
        TestAssert.True(Sealed(match, 1), "W is sealed when the ball leaves");
        for (var i = 0; i < 40 && !Free(match, 1); i++) match.Advance(Step);
        TestAssert.True(Sealed(match, 0), "the ball still flies");
        var before = match.Foe.Health;
        TestAssert.True(match.Cast(1, null, at: match.Hero.Position), "W is accepted in flight");
        match.Advance(Step);
        TestAssert.True(Sealed(match, 0), "the ball still flies when W has hit");
        TestAssert.True(match.Foe.Health < before - 50.0, "W hits around Orianna, where the ball lands");
        match.Advance(0.4);
        TestAssert.True(!Sealed(match, 0), "the seals end with the flight");
    }
}

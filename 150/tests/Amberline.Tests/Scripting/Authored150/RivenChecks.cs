using Amberline.Core;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>Riven's cadence, measured on Riot's 1.0.0.151 replays. Helpers in ZiggsChecks.cs.</summary>
public static partial class ChampionLiveRegressionChecks
{
    // The times (s) her Broken Wings strikes start, her attack hits and nothing else is asked: afterStep says when to press.
    private static List<double> RivenStrikes150(Match match, Entity riven, Entity foe, Func<int, double, double, bool> press)
    {
        var strikes = new List<double>();
        var stacks = RivenStacks(riven, "RivenTriCleave");
        var hit = -1.0;
        var last = foe.Health;
        for (var t = 0.0; t < 3.0 && strikes.Count < 3; t += 1.0 / 30.0)
        {
            if (press(strikes.Count, strikes.Count == 0 ? -1.0 : strikes[^1], hit)) match.TryCastGround(0, 0, foe.Position);
            match.Runtime.Tick(1.0 / 30.0);
            var now = RivenStacks(riven, "RivenTriCleave");
            // The third strike clears the stacks.
            if (now != stacks) { strikes.Add(t); if (strikes.Count < 3) match.Attack(0, foe); }
            stacks = now;
            if (foe.Health < last - 0.01) hit = t;
            last = foe.Health;
        }
        return strikes;
    }

    private static (Match Match, Entity Riven, Entity Foe) RivenBesideAnnie150()
    {
        var match = new Match("Riven", Team.Order, enemyChampion: "Annie");
        var riven = match.Hero(0);
        var annie = match.Hero(1);
        RivenLearn(match, riven);
        RealHealth150(match, annie);
        annie.Health = annie.MaxHealth = 100000;
        annie.Position = new Position2(riven.Position.X + 150.0, riven.Position.Z);
        match.Runtime.Tick(0.3);
        return (match, riven, annie);
    }

    // Riot: 0.49 s or more between two strikes for 90 % of 233 pairs, 0.51 to 0.58 s from a released second strike to the third (37 of 37).
    [Check("scripting.authored150-riven-hammered-broken-wings-keep-riots-gap")]
    public static void RivenHammeredBrokenWings()
    {
        var (match, riven, annie) = RivenBesideAnnie150();
        using var _ = match;
        var strikes = RivenStrikes150(match, riven, annie, (_, _, _) => true);
        TestAssert.Equal(3, strikes.Count, "three strikes");
        var gaps = $"{strikes[1] - strikes[0]:0.00} s then {strikes[2] - strikes[1]:0.00} s";
        TestAssert.True(strikes[1] - strikes[0] is > 0.39 and < 0.7, "the second strike leaves when the buffer ends: " + gaps);
        TestAssert.True(strikes[2] - strikes[1] is > 0.45 and < 0.7, "the third does not leave early: " + gaps);
    }

    // The cancel: each strike resets the attack, the hit lands about 0.5 s after the strike and the next strike may follow at once
    // (Riot: strike to strike with a hit between, 0.52 s at best over 39 pairs, 0.62 s in the middle).
    [Check("scripting.authored150-riven-weaves-an-attack-between-two-broken-wings")]
    public static void RivenWeavesAttacks()
    {
        var (match, riven, annie) = RivenBesideAnnie150();
        using var _ = match;
        var strikes = RivenStrikes150(match, riven, annie, (count, last, hit) => count == 0 || hit > last + 0.3);
        TestAssert.Equal(3, strikes.Count, "three strikes, an attack landed after each");
        TestAssert.True(strikes[1] - strikes[0] is > 0.45 and < 0.75 && strikes[2] - strikes[1] is > 0.45 and < 0.75,
            $"strike, hit, strike: {strikes[1] - strikes[0]:0.00} s then {strikes[2] - strikes[1]:0.00} s");
    }
}

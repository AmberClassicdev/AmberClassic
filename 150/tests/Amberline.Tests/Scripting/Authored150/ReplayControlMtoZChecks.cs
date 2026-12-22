using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>The four values the 22 December 2026 control of the champions M to Z found different from Riot's replays (1.0.0.146 to 154).</summary>
public static partial class ChampionLiveRegressionChecks
{
    // Riot's 0x61: 247 of 266 throws of 300 units and more are on these steps, 46 of 46 in 1.0.0.150.
    [Check("authored150.replays-syndra-w-flies-at-riots-speed-for-its-distance")]
    public static void SyndraWSteps()
    {
        (double Speed, double Gravity) Step(double distance) => distance switch
        {
            < 175 => (800, 550), < 220 => (800, 350), < 270 => (800, 275), < 300 => (800, 200),
            < 400 => (1025, 175), < 500 => (1100, 135), < 600 => (1200, 110), < 700 => (1200, 75), < 800 => (1300, 62),
            < 900 => (1400, 57), < 1000 => (1500, 47), < 1100 => (1500, 35), < 1200 => (1500, 30), _ => (1600, 20),
        };
        var steps = new HashSet<(double, double)>();
        var wrong = new List<string>();
        foreach (var reach in new[] { -900.0, -800.0, -700.0, -600.0, -500.0, -400.0, -300.0, -150.0, 150.0, 250.0, 300.0, 370.0, 420.0, 520.0, 620.0, 720.0, 820.0, 920.0 })
        {
            using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
            var syndra = match.Hero(0);
            // Along the middle lane, on open ground; no throw within 10 units of a step, the object still drifts by a unit or two before it leaves.
            syndra.Position = new Position2(7000.0, 7000.0);
            match.Hero(1).Position = new Position2(2000.0, 2000.0);
            Position2 At(double along) => new(7000.0 + along / Math.Sqrt(2.0), 7000.0 + along / Math.Sqrt(2.0));
            TestAssert.True(Cast150(match, syndra, 0, At(300.0)), "Dark Sphere is cast");
            for (var i = 0; i < 30; i++) match.Runtime.Tick(1.0 / 30.0);
            var sphere = Spheres150(match).Single();
            TestAssert.True(Cast150(match, syndra, 1, sphere.Position), "Force of Will grabs");
            for (var i = 0; i < 30; i++) match.Runtime.Tick(1.0 / 30.0);
            var from = sphere.Position;
            TestAssert.True(Cast150(match, syndra, 1, At(reach)), "Force of Will throws");
            for (var i = 0; i < 15 && sphere.ForcedMove is null; i++) { from = sphere.Position; match.Runtime.Tick(1.0 / 30.0); }
            var flight = sphere.ForcedMove ?? throw new InvalidOperationException($"no flight for a throw at {reach}");
            var length = Dist150(from, flight.Destination);
            var expected = Step(length);
            Console.WriteLine($"SYNDRAW {reach} length {length:0.0} speed {flight.Speed} gravity {flight.DashGravity} riot {expected}");
            if (Math.Abs(expected.Speed - flight.Speed) > 0.5 || Math.Abs(expected.Gravity - flight.DashGravity) > 0.5)
                wrong.Add($"{length:0}: {flight.Speed}/{flight.DashGravity}, not {expected}");
            steps.Add(expected);
        }
        TestAssert.True(wrong.Count == 0, "speed and gravity of each throw: " + string.Join(" | ", wrong));
        TestAssert.True(steps.Count >= 8, $"throws on 8 steps or more ({steps.Count})");
    }

    /// <summary>A champion's speed before the soft cap under 220 (110 + half of it): what the slows multiply.</summary>
    private static double Uncapped150(double speed) => speed < 220.0 ? (speed - 110.0) * 2.0 : speed;

    // Replicated speeds: of 39 already slowed heroes 27 fit "the strongest in full, the others at 35 %" alone, none a sum.
    [Check("authored150.replays-rengar-e-stacks-as-a-multiplicative-slow")]
    public static void RengarESlowStacks()
    {
        double Left(double other, double bonus)
        {
            using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
            var rengar = match.Hero(0);
            var annie = match.Hero(1);
            rengar.Position = new Position2(6000.0, 6000.0);
            annie.Position = new Position2(6250.0, 6250.0);
            RealHealth150(match, annie);
            if (other > 0.0) match.Runtime.Buffs.AddBuff(annie, "ProbeSlow", BuffType.Slow, 20.0, rengar.NetId, new BuffPayload { MoveSpeedMult = -other });
            if (bonus > 0.0) match.Runtime.Buffs.AddBuff(annie, "ProbeHaste", BuffType.Haste, 20.0, annie.NetId, new BuffPayload { MoveSpeedPercent = bonus });
            match.Runtime.HeroStats.Refresh(annie);
            var before = Uncapped150(annie.Speed);
            TestAssert.True(Cast150(match, rengar, 2, annie.Position, annie), "Bola Strike is cast");
            for (var i = 0; i < 45 && !HasBuff150(annie, "RengarESlow"); i++) match.Runtime.Tick(1.0 / 30.0);
            TestAssert.True(HasBuff150(annie, "RengarESlow"), "slowed");
            match.Runtime.HeroStats.Refresh(annie);
            return Uncapped150(annie.Speed) / before;
        }

        var (alone, hasted, behind) = (Left(0.0, 0.0), Left(0.0, 0.10), Left(0.6, 0.0));
        var slow = 1.0 - alone;
        Console.WriteLine($"RENGARE alone {alone:0.000} with 10 % haste {hasted:0.000} behind a 60 % slow {behind:0.000}");
        TestAssert.True(slow > 0.25, $"slowed ({alone:0.000})");
        TestAssert.Near(alone, hasted, 0.005, "the same share of a hero with 10 % bonus speed");
        TestAssert.Near(1.0 - 0.35 * slow, behind, 0.005, "35 % of it behind a 60 % slow");
    }

    // Replicated speeds: 0.93 in the 13 charges of a slowed Varus, 0.80 otherwise.
    [Check("authored150.replays-varus-q-slows-a-slowed-varus-by-seven-percent")]
    public static void VarusQSlowStacks()
    {
        foreach (var (other, expected) in new[] { (0.0, 0.80), (0.4, 0.93) })
        {
            using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
            var varus = match.Hero(0);
            if (other > 0.0) match.Runtime.Buffs.AddBuff(varus, "ProbeSlow", BuffType.Slow, 20.0, match.Hero(1).NetId, new BuffPayload { MoveSpeedMult = -other });
            match.Runtime.HeroStats.Refresh(varus);
            var before = Uncapped150(varus.Speed);
            TestAssert.True(Cast150(match, varus, 0, new Position2(varus.Position.X + 600.0, varus.Position.Z)), "cast");
            match.Runtime.Tick(0.5);
            match.Runtime.HeroStats.Refresh(varus);
            Console.WriteLine($"VARUSQ other {other} ratio {Uncapped150(varus.Speed) / before:0.000}");
            TestAssert.Near(expected, Uncapped150(varus.Speed) / before, 0.005, $"behind a slow of {other}");
        }
    }

    // Riot's 0x61: 122 to 126 units, 7 of 7. An enemy within 210 of the charge's path is run over instead, and thrown in a random direction.
    [Check("authored150.replays-nautilus-r-throws-as-far-as-riots")]
    public static void NautilusRThrowLength()
    {
        var lengths = new List<(double Behind, double Angle, double Length)>();
        foreach (var (behind, angle) in new[] { (225.0, 40.0), (235.0, 50.0), (250.0, 30.0), (250.0, 60.0), (262.0, 45.0) })
        {
            using var match = new Match("Nautilus", Team.Order, enemyChampion: "Annie", extraEnemy: true, extraEnemyChampion: "Ashe");
            var nautilus = match.Hero(0);
            var annie = match.Hero(1);
            var ashe = match.Hero(2);
            nautilus.Position = new Position2(6000.0, 6000.0);
            annie.Position = new Position2(6500.0, 6500.0);
            var heading = angle * Math.PI / 180.0;
            ashe.Position = new Position2(6500.0 + behind * Math.Cos(heading), 6500.0 + behind * Math.Sin(heading));
            RealHealth150(match, ashe);
            TestAssert.True(Cast150(match, nautilus, 3, annie.Position, annie), "Depth Charge is cast on Annie");
            var length = 0.0;
            for (var i = 0; i < 75 && length == 0.0; i++)
            {
                var from = ashe.Position;
                match.Runtime.Tick(1.0 / 30.0);
                if (ashe.ForcedMove is { } push) length = Dist150(from, push.Destination);
            }
            TestAssert.True(HasBuff150(ashe, "NautilusKnockAway"), $"thrown away from the target, not run over ({behind} behind)");
            Console.WriteLine($"NAUTR behind {behind} at {angle} length {length:0.0}");
            lengths.Add((behind, angle, length));
        }
        foreach (var (behind, angle, length) in lengths) TestAssert.Near(125.0, length, 3.5, $"thrown from {behind} behind the target at {angle}");
        TestAssert.Near(125.0, lengths.Average(one => one.Length), 2.0, "on average");
    }
}

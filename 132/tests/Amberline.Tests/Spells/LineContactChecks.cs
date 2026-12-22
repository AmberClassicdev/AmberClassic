using Amberline.Core;

namespace Amberline.Tests;

public static partial class ChampionLiveRegressionChecks
{
    /// <summary>
    /// Recorded 1.0.0.132 games (22 December 2026): a line missile hits a unit when its head passes the unit's centre, within LineWidth plus the
    /// unit's radius of the path, and nothing whose centre is beyond its range (BbLineMissile.Contact). Ezreal's Mystic Shot: LineWidth 60, and a
    /// champion's radius is 65, so the first touch would come 125 units sooner.
    /// </summary>
    [Check("spells-live-line-hits-when-its-head-passes-the-centre")]
    public static void LineHitsWhenItsHeadPassesTheCentre()
    {
        // The seconds from the press to the damage, or null when the foe is missed.
        static double? HitAfter(double along, double aside, double walk = 0.0)
        {
            using var match = new Match("Ezreal", Team.Order, enemyChampion: "Vayne");
            var caster = match.Hero(0);
            var foe = match.Hero(1);
            var origin = caster.Position;
            foe.Position = origin + new Position2(along, aside);
            SpellStep(match, 0);
            var health = foe.Health;
            match.CastGround(0, origin + new Position2(900, 0), 0);
            const double step = 1.0 / 120.0;
            for (var tick = 1; tick <= 240; tick++)
            {
                foe.Position = origin + new Position2(along - walk * step * tick, aside);
                SpellStep(match, step);
                if (foe.Health < health) return tick * step;
            }
            return null;
        }

        var near = HitAfter(400, 0)!.Value;
        var far = HitAfter(800, 0)!.Value;
        TestAssert.Near(400.0 / 2000.0, far - near, 0.0171, "400 units farther take 0.2 s more at 2000 units per second");
        TestAssert.Near(near, HitAfter(400, 120)!.Value, 0.0085, "a foe beside the path is hit when the head passes it, as one on the path");
        TestAssert.True(HitAfter(400, 124.0) is not null, "124 to the side is within 60 + 65");
        TestAssert.True(HitAfter(400, 126.0) is null, "126 to the side is not");
        var data = Amberline.Data.GameData.Default.Spell("EzrealMysticShotMissile");
        var range = data.LineRangeAt(1);
        TestAssert.True(HitAfter(range - 5.0, 0) is not null, $"a centre just inside the range ({range}) is hit");
        TestAssert.True(HitAfter(range + 5.0, 0) is null, "a centre just beyond it is not");
        TestAssert.True(HitAfter(-5.0, 0) is null, "a centre behind the start is not");
        // A foe running at the missile steps over the head between two ticks at some of these distances; none may slip through.
        for (var along = 700.0; along < 720.0; along += 1.0)
            TestAssert.True(HitAfter(along, 0, walk: 400.0) is not null, $"a foe running at the missile from {along} is hit");
    }
}

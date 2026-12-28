using Amberline.Core;

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

public enum PowerKind { Damage, Speed, Range }

/// <summary>A marked place of the ground: the tower that stands on it is stronger.</summary>
public sealed record PowerSpot(Position2 At, PowerKind Kind, int Lane)
{
    /// <summary>How far from the mark the middle of the tower may be.</summary>
    public const double Radius = 90.0;
    public const double Bonus = 0.15;

    public void Apply(TowerStats stats)
    {
        switch (Kind)
        {
            case PowerKind.Damage: stats.Scale(TowerStat.Damage, 1.0 + Bonus); break;
            case PowerKind.Speed: stats.Scale(TowerStat.Speed, 1.0 + Bonus); break;
            case PowerKind.Range:
                stats.Scale(TowerStat.Range, 1.0 + Bonus);
                stats.Scale(TowerStat.AuraRange, 1.0 + Bonus);
                break;
        }
    }
}

/// <summary>
/// Draws the marked places of a game: one of each kind beside every lane in use, at the start, the middle and the end of the road. Every lane
/// has the same kinds at the same share of its road, so that no side of a duel is better off.
/// </summary>
public static class PowerSpots
{
    /// <summary>From the middle of the road to a place beside it: the nearest at which the widest tower stands almost everywhere.</summary>
    private const double Aside = 340.0;
    /// <summary>The widest tower fits on every place.</summary>
    private static readonly double Room = TowerCatalog.All.Max(kind => kind.Size);
    private const double Apart = 500.0;
    private const int Tries = 400;
    private static readonly (double From, double To)[] Parts = [(0.08, 0.32), (0.36, 0.62), (0.66, 0.90)];

    public static IReadOnlyList<PowerSpot> Draw(TowerDefenseMap map, int lanes, Random random)
    {
        var kinds = Enum.GetValues<PowerKind>();
        random.Shuffle(kinds);
        List<PowerSpot> spots = [];
        for (var part = 0; part < Parts.Length; part++)
            for (var turn = 0; turn < Tries; turn++)
            {
                var share = Parts[part].From + (Parts[part].To - Parts[part].From) * random.NextDouble();
                var side = random.Next(2) * 2 - 1;
                List<PowerSpot> drawn = [];
                for (var lane = 0; lane < lanes; lane++)
                    if (new[] { side, -side }.Select(each => Beside(map.Lanes[lane], share, each)).Where(at => map.CanBuild(at, Room)
                            && spots.Concat(drawn).All(spot => Distance(spot.At, at) >= Apart)).Cast<Position2?>().FirstOrDefault() is { } free)
                        drawn.Add(new PowerSpot(free, kinds[part], lane));
                if (drawn.Count < lanes) continue;
                spots.AddRange(drawn);
                break;
            }
        return spots;
    }

    /// <summary>The place a tower at this point stands on, if any. With <paramref name="lane"/>, the places of the other lanes do not count.</summary>
    public static PowerSpot? Under(this IReadOnlyList<PowerSpot> spots, Position2 at, int? lane = null) =>
        spots.FirstOrDefault(spot => (lane is null || spot.Lane == lane) && Distance(spot.At, at) <= PowerSpot.Radius);

    /// <summary>Whether a tower of this size would keep the widest one off a marked place of another lane.</summary>
    public static bool Blocks(this IReadOnlyList<PowerSpot> spots, Position2 at, double size, int lane) =>
        spots.Any(spot => spot.Lane != lane && Distance(spot.At, at) < size + Room);

    private static Position2 Beside(TowerDefenseLane lane, double share, int side)
    {
        var (here, ahead) = (lane.At(lane.Total * share), lane.At(lane.Total * share + 60.0));
        var length = Math.Max(1.0, Distance(here, ahead));
        return new Position2(here.X - side * Aside * (ahead.Z - here.Z) / length, here.Z + side * Aside * (ahead.X - here.X) / length);
    }

    private static double Distance(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
}

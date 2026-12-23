using Amberline.Core;

namespace Amberline.Simulation.Maps.TowerDefense.Rules;

/// <summary>How much a map helps the towers: its good places see more or less road, for a longer or a shorter time.</summary>
public static class TdGround
{
    private const double Reach = 600, Aside = 260, Step = 60, TowerSize = 65;

    /// <summary>The product of the good places' road and the road's length on the maps the health was set on ("Spirales" and "Deux vallées").</summary>
    private const double Reference = 31_000_000;

    /// <summary>On every enemy's health, 1 for the reference maps. In a simulation of the real towers it brings the three maps close together.</summary>
    public static double HealthFactor(TowerDefenseMap map)
    {
        var road = map.Lanes.SelectMany(lane => Enumerable.Range(0, (int)(lane.Total / Step)).Select(step => lane.At(step * Step))).ToArray();
        var first = map.Lanes[0];
        var seen = new List<double>();
        for (double at = 0; at + Step < first.Total; at += 200)
        {
            var (here, ahead) = (first.At(at), first.At(at + Step));
            double length = Math.Max(1, Math.Sqrt(Square(here, ahead)));
            foreach (int side in new[] { -1, 1 })
            {
                var place = new Position2(here.X - side * Aside * (ahead.Z - here.Z) / length, here.Z + side * Aside * (ahead.X - here.X) / length);
                if (map.CanBuild(place, TowerSize))
                    seen.Add(Step * road.Count(point => Square(point, place) <= Reach * Reach));
            }
        }

        // A map without a place beside its road tells nothing.
        if (seen.Count == 0)
            return 1.0;
        double good = seen.OrderDescending().Take(Math.Max(1, seen.Count / 5)).Average();
        return Math.Clamp(good * first.Total / Reference, 0.7, 1.6);
    }

    private static double Square(Position2 a, Position2 b) => (a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z);
}

using System.Globalization;
using Amberline.Core;

namespace Amberline.Simulation.Maps.TowerDefense;

/// <summary>What a cell of the map is for: nothing (woods, rocks, the nexus), a tower's ground, or the enemies' road.</summary>
public enum TowerDefenseZone : byte { Closed, Build, Path }

/// <summary>One player's side: the enemies' road, where the player's champion starts and the point the enemies must not reach.</summary>
public sealed class TowerDefenseLane
{
    private readonly double[] _distance;

    public TowerDefenseLane(IReadOnlyList<Position2> path, Position2 hero, Position2 nexus)
    {
        if (path.Count < 2) throw new InvalidDataException("A tower defense lane needs two points or more.");
        (Path, Hero, Nexus) = (path, hero, nexus);
        _distance = new double[path.Count];
        for (var i = 1; i < path.Count; i++) _distance[i] = _distance[i - 1] + Length(path[i] - path[i - 1]);
    }

    public IReadOnlyList<Position2> Path { get; }
    public Position2 Hero { get; }
    public Position2 Nexus { get; }

    /// <summary>The road's length, in units.</summary>
    public double Total => _distance[^1];

    /// <summary>The point of the road at a distance from its start.</summary>
    public Position2 At(double distance)
    {
        var i = SegmentAt(distance);
        var share = Math.Clamp((distance - _distance[i]) / Math.Max(_distance[i + 1] - _distance[i], 1e-6), 0.0, 1.0);
        var step = Path[i + 1] - Path[i];
        return new Position2(Path[i].X + step.X * share, Path[i].Z + step.Z * share);
    }

    /// <summary>The road still ahead of a unit that walked <paramref name="distance"/>, from where it stands.</summary>
    public List<Position2> Ahead(Position2 from, double distance)
    {
        List<Position2> route = [from];
        for (var i = SegmentAt(distance) + 1; i < Path.Count; i++) route.Add(Path[i]);
        return route;
    }

    /// <summary>
    /// How far along the road a unit is. The road crosses itself on some maps, so the search only goes forward from the segment of
    /// <paramref name="before"/>, the last answer; a unit pushed back may lose ground inside that segment, never more.
    /// </summary>
    public double Progress(Position2 unit, double before)
    {
        for (var i = SegmentAt(before); ; i++)
        {
            var step = Path[i + 1] - Path[i];
            var length = _distance[i + 1] - _distance[i];
            var along = ((unit.X - Path[i].X) * step.X + (unit.Z - Path[i].Z) * step.Z) / Math.Max(length, 1e-6);
            if (along < length || i + 2 >= Path.Count) return _distance[i] + Math.Clamp(along, 0.0, length);
        }
    }

    private int SegmentAt(double distance)
    {
        var i = 0;
        while (i + 2 < Path.Count && _distance[i + 1] <= distance) i++;
        return i;
    }

    private static double Length(Position2 v) => Math.Sqrt(v.X * v.X + v.Z * v.Z);
}

/// <summary>
/// The map built by 150/tools/towerdefense, read from the TowerDefense.txt it puts beside the map's files:
/// "path|x,z;x,z…", "hero|x,z" and "nexus|x,z" once per lane, then "zones|minX,minZ,cell,columns,rows" and one line per row, south first
/// ('.' closed, 'b' build, 'p' path).
/// </summary>
public sealed class TowerDefenseMap
{
    private readonly TowerDefenseZone[] _zones;
    private readonly double _minX, _minZ, _cell;
    private readonly int _columns, _rows;

    private TowerDefenseMap(IReadOnlyList<TowerDefenseLane> lanes, TowerDefenseZone[] zones, double[] grid)
    {
        (Lanes, _zones) = (lanes, zones);
        (_minX, _minZ, _cell, _columns, _rows) = (grid[0], grid[1], grid[2], (int)grid[3], (int)grid[4]);
    }

    public IReadOnlyList<TowerDefenseLane> Lanes { get; }

    public TowerDefenseZone ZoneAt(Position2 point)
    {
        var column = (int)Math.Floor((point.X - _minX) / _cell);
        var row = (int)Math.Floor((point.Z - _minZ) / _cell);
        return column < 0 || row < 0 || column >= _columns || row >= _rows ? TowerDefenseZone.Closed : _zones[row * _columns + column];
    }

    /// <summary>Whether a disc stands on tower ground only. Other towers are the caller's to check.</summary>
    public bool CanBuild(Position2 point, double radius)
    {
        if (ZoneAt(point) != TowerDefenseZone.Build) return false;
        for (var k = 0; k < 16; k++)
        {
            var angle = k * Math.PI / 8;
            if (ZoneAt(new Position2(point.X + radius * Math.Cos(angle), point.Z + radius * Math.Sin(angle))) != TowerDefenseZone.Build) return false;
        }
        return true;
    }

    public static TowerDefenseMap Load(string file)
    {
        List<Position2[]> paths = [];
        List<Position2> heroes = [], nexuses = [];
        var lines = File.ReadAllLines(file);
        for (var i = 0; i < lines.Length; i++)
        {
            var parts = lines[i].Split('|');
            if (parts.Length != 2) continue;
            switch (parts[0])
            {
                case "path": paths.Add(parts[1].Split(';').Select(Point).ToArray()); break;
                case "hero": heroes.Add(Point(parts[1])); break;
                case "nexus": nexuses.Add(Point(parts[1])); break;
                case "zones":
                    var grid = parts[1].Split(',').Select(Number).ToArray();
                    var zones = lines.Skip(i + 1).Take((int)grid[4]).SelectMany(row => row.Select(cell => cell switch
                    {
                        'b' => TowerDefenseZone.Build, 'p' => TowerDefenseZone.Path, _ => TowerDefenseZone.Closed,
                    })).ToArray();
                    if (zones.Length != (int)grid[3] * (int)grid[4]) throw new InvalidDataException($"{file}: the zones do not have the announced size.");
                    return new TowerDefenseMap(paths.Select((path, lane) => new TowerDefenseLane(path, heroes[lane], nexuses[lane])).ToArray(), zones, grid);
            }
        }
        throw new InvalidDataException($"{file}: no zones.");
    }

    private static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);

    private static Position2 Point(string text)
    {
        var xz = text.Split(',');
        return new Position2(Number(xz[0]), Number(xz[1]));
    }
}

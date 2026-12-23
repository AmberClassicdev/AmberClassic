using System.Globalization;
using Amberline.Core;

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

/// <summary>
/// Development only, with the demo's enemies: AMBERLINE_TD_TRY="Ashe:4-2-0@3300,8600;Ashe:4-0-0+Anivia:0-4-0@4000,8700" puts finished towers and
/// fusions on the map; "all@x,z;x,z" shows every fusion in turn on those spots. The log gets what each one dealt (td.tower).
/// </summary>
internal sealed class TowerTrials
{
    private const double Turn = 12.0;
    /// <summary>The first enemies need this long to spread over the path.</summary>
    private const double Opening = 50.0;

    private readonly ITowerDefenseGame _game;
    private readonly TowersModule _towers;
    private readonly List<(Position2 At, Tower? Tower, double Since)> _spots = [];
    private int _next;
    private readonly double _open;
    private readonly bool _everyFusion;
    private double _report;

    public TowerTrials(ITowerDefenseGame game, TowersModule towers, string setting)
    {
        (_game, _towers, _report, _open) = (game, towers, game.Now + Turn, game.Now + Opening);
        if (setting.StartsWith("all@", StringComparison.Ordinal))
        {
            _everyFusion = true;
            _spots.AddRange(setting[4..].Split(';').Select(at => (Point(at), (Tower?)null, 0.0)));
            return;
        }
        foreach (var one in setting.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var (what, at) = (one.Split('@')[0].Split('+'), Point(one.Split('@')[1]));
            var tower = Finished(what[0], at);
            if (tower is not null && what.Length > 1 && Finished(what[1], at) is { } partner) tower = _towers.Fuse(tower, partner);
            _spots.Add((at, tower, game.Now));
        }
    }

    public void Tick(double now)
    {
        if (_everyFusion && now >= _open)
            for (var spot = 0; spot < _spots.Count; spot++)
            {
                var (at, tower, since) = _spots[spot];
                if (tower is not null && now < since + Turn) continue;
                if (tower is not null) { Report(tower, now - since); _towers.Sell(tower); }
                if (_next >= TowerCatalog.Fusions.Count) { _spots[spot] = (at, null, now); continue; }
                var fusion = TowerCatalog.Fusions[_next++];
                _spots[spot] = (at, Finished(fusion.First.Id + ":4-2-0", at) is { } first && Finished(fusion.Second.Id + ":0-4-2", at) is { } second
                    ? _towers.Fuse(first, second) : null, now);
            }
        if (now < _report) return;
        _report = now + Turn;
        foreach (var (_, tower, since) in _spots) if (tower is not null) Report(tower, now - since);
    }

    private Tower? Finished(string what, Position2 at)
    {
        var parts = what.Split(':');
        if (_towers.Build(_game.Players[0], TowerCatalog.All.Single(kind => kind.Id == parts[0]), at) is not { } tower) return null;
        var levels = parts.Length > 1 ? parts[1].Split('-').Select(int.Parse).ToArray() : [];
        for (var branch = 0; branch < levels.Length; branch++)
            for (var level = 0; level < levels[branch]; level++) _towers.Upgrade(tower, branch);
        return tower;
    }

    private void Report(Tower tower, double seconds) => _game.Engine.Log?.Write("GAMEPLAY", "INFO", "td.tower", new Dictionary<string, object?>
    {
        ["tower"] = tower.Title, ["id"] = tower.Fusion?.Id ?? tower.Kind.Id, ["levels"] = string.Join("-", tower.Build.Levels),
        ["cost"] = tower.Build.Spent + (tower.Twin?.Build.Spent ?? 0) + (tower.Fusion?.Cost ?? 0),
        ["seconds"] = Math.Round(seconds, 1), ["dealt"] = Math.Round(tower.Dealt), ["kills"] = tower.Kills,
    });

    private static Position2 Point(string at)
    {
        var parts = at.Split(',');
        return new Position2(double.Parse(parts[0], CultureInfo.InvariantCulture), double.Parse(parts[1], CultureInfo.InvariantCulture));
    }
}

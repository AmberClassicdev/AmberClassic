using System.Globalization;
using Amberline.Core;

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

/// <summary>
/// Development only: AMBERLINE_TD_TRY="Ashe:4-2-0@3300,8600;Ashe:4-0-0+Anivia:0-4-0@4000,8700" puts finished towers and
/// fusions on the map; "all@x,z;x,z" shows every fusion in turn on those spots,
/// "ultimates@x,z;x,z" the sixteen towers, each setting its ultimate off (td.ultimate). The log gets what each one dealt (td.tower).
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
    private readonly IReadOnlyList<Func<Position2, Tower?>> _parade = [];
    private readonly HashSet<Tower> _fired = [];
    private readonly bool _ultimates;
    private double _report;

    public TowerTrials(ITowerDefenseGame game, TowersModule towers, string setting)
    {
        (_game, _towers, _report, _open) = (game, towers, game.Now + Turn, game.Now + Opening);
        _ultimates = setting.StartsWith("ultimates@", StringComparison.Ordinal);
        if (_ultimates || setting.StartsWith("all@", StringComparison.Ordinal))
        {
            _parade = _ultimates
                ? TowerCatalog.All.Select(kind => (Func<Position2, Tower?>)(at => Finished(kind.Id + ":4-2-0", at))).ToArray()
                : TowerCatalog.Fusions.Select(fusion => (Func<Position2, Tower?>)(at =>
                    Finished(fusion.First.Id + ":4-2-0", at) is { } first && Finished(fusion.Second.Id + ":0-4-2", at) is { } second ? _towers.Fuse(first, second) : null)).ToArray();
            _spots.AddRange(setting[(setting.IndexOf('@') + 1)..].Split(';').Select(at => (Point(at), (Tower?)null, 0.0)));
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
        if (_parade.Count > 0 && now >= _open)
            for (var spot = 0; spot < _spots.Count; spot++)
            {
                var (at, tower, since) = _spots[spot];
                if (_ultimates && tower is not null && now >= since + Turn / 3 && _fired.Add(tower)) Fire(tower);
                if (tower is not null && now < since + Turn) continue;
                if (tower is not null) { Report(tower, now - since); _towers.Sell(tower); }
                _spots[spot] = (at, _next < _parade.Count ? _parade[_next++](at) : null, now);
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

    private void Fire(Tower tower)
    {
        var before = tower.Dealt;
        var refusal = _towers.FireUltimate(tower);
        _game.Engine.Log?.Write("GAMEPLAY", "INFO", "td.ultimate", new Dictionary<string, object?>
        {
            ["tower"] = tower.Kind.Id, ["name"] = tower.Kind.Ultimate.Name, ["refusal"] = refusal, ["dealt"] = Math.Round(tower.Dealt - before), ["again"] = _towers.FireUltimate(tower),
        });
    }

    private void Report(Tower tower, double seconds) => _game.Engine.Log?.Write("GAMEPLAY", "INFO", "td.tower", new Dictionary<string, object?>
    {
        ["tower"] = tower.Title, ["id"] = tower.Fusion?.Id ?? tower.Kind.Id, ["levels"] = string.Join("-", tower.Build.Levels),
        ["cost"] = tower.Build.Spent + (tower.Twin?.Build.Spent ?? 0) + (tower.Fusion?.Cost ?? 0),
        ["seconds"] = Math.Round(seconds, 1), ["dealt"] = Math.Round(tower.Dealt), ["kills"] = tower.Kills, ["shocks"] = tower.Shocks, ["rank"] = tower.Rank, ["damage"] = Math.Round(tower.Damage),
    });

    private static Position2 Point(string at)
    {
        var parts = at.Split(',');
        return new Position2(double.Parse(parts[0], CultureInfo.InvariantCulture), double.Parse(parts[1], CultureInfo.InvariantCulture));
    }
}

using System.Globalization;
using Amberline.Core;

namespace Amberline.Simulation.Maps.TowerDefense;

/// <summary>
/// A stand-in until the rules and the towers exist, and a load test after: an endless file of enemies on every lane, and basic towers.
/// AMBERLINE_TD_COUNT (alive per lane), _GAP (seconds), _HEALTH, _ENEMIES ("skin,skin") and _TOWERS ("Ashe@x,z;…").
/// </summary>
internal sealed class DemoModule : ITowerDefenseModule
{
    private readonly int _count = (int)Number("COUNT", 20);
    private readonly double _gap = Number("GAP", 0.6);
    /// <summary>Its own simple towers: the towers part drives the others.</summary>
    private readonly List<Entity> _mine = [];
    private readonly double _health = Number("HEALTH", 500);
    private readonly string[] _enemies = Setting("ENEMIES", "Red_Minion_Basic,Red_Minion_Wizard,Red_Minion_MechCannon,Wolf,LesserWraith,Golem").Split(',');
    private ITowerDefenseGame _game = null!;
    private double _next, _report;
    private int _spawned, _killed, _leaked;

    public static bool Enabled => Environment.GetEnvironmentVariable("AMBERLINE_TD_DEMO") == "1";

    public void Start(ITowerDefenseGame game)
    {
        _game = game;
        _next = game.Now;
        game.EnemyKilled += (_, _) => _killed++;
        game.EnemyLeaked += _ => _leaked++;
        foreach (var text in Setting("TOWERS", "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = text.Split('@', ',');
            var at = new Position2(double.Parse(parts[1], CultureInfo.InvariantCulture), double.Parse(parts[2], CultureInfo.InvariantCulture));
            if (game.Engine.Units.SpawnEncounterUnit(parts[0], at, Team.Order) is not { } tower) continue;
            tower.Speed = 0;
            tower.AttackRange = Math.Max(tower.AttackRange, 550);
            game.Towers.Add(tower);
            _mine.Add(tower);
        }
    }

    public void Tick(double now)
    {
        if (now >= _next && _game.Enemies.Count < _count * _game.Map.Lanes.Count)
        {
            _next = Math.Max(_next, now - 1.0) + _gap;
            for (var lane = 0; lane < _game.Map.Lanes.Count; lane++)
                _game.Spawn(new TowerDefenseSpawn("demo", _enemies[_spawned++ % _enemies.Length], lane, _health, 325));
        }
        foreach (var tower in _mine)
        {
            if (tower.AttackCooldown > 0.0) continue;
            var target = _game.Enemies.FirstOrDefault(enemy => enemy.Unit.Alive && Within(tower, enemy.Unit));
            if (target is not null) _game.Engine.Combat.QueueBasicAttack(tower, target.Unit);
        }
        if (now < _report) return;
        _report = now + 5.0;
        _game.ShowLine(0, $"Kills {_killed}   Leaks {_leaked}");
        _game.Engine.Log?.Write("GAMEPLAY", "INFO", "td.demo", new Dictionary<string, object?>
        {
            ["at"] = now, ["alive"] = _game.Enemies.Count, ["spawned"] = _spawned, ["killed"] = _killed, ["leaked"] = _leaked,
            ["first"] = _game.Enemies.Count > 0 ? Math.Round(_game.Enemies[0].Progress) : 0,
        });
    }

    private static bool Within(Entity tower, Entity unit)
    {
        var delta = tower.Position - unit.Position;
        return delta.X * delta.X + delta.Z * delta.Z <= tower.AttackRange * tower.AttackRange;
    }

    private static string Setting(string name, string absent) => Environment.GetEnvironmentVariable("AMBERLINE_TD_" + name) is { Length: > 0 } value ? value : absent;
    private static double Number(string name, double absent) => double.Parse(Setting(name, absent.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);
}

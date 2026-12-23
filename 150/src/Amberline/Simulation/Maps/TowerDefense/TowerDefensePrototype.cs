using System.Globalization;
using Amberline.Core;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Movement;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Simulation.Maps.TowerDefense;

/// <summary>
/// NOT RETAIL, personal project: feasibility prototype of a tower defense mode. Enemies walk one fixed route, towers are champion characters
/// that shoot them with their own basic attack. Switched on by AMBERLINE_TD=1; nothing of it runs otherwise.
/// AMBERLINE_TD_PATH="x,z;x,z;…" is the route's anchors, AMBERLINE_TD_COUNT the enemies kept alive, AMBERLINE_TD_ENEMIES and
/// AMBERLINE_TD_TOWERS ("Ashe@x,z;…") what is spawned, AMBERLINE_TD_START the game time it begins at.
/// </summary>
internal sealed class TowerDefensePrototype(WorldState world, BbUnitCharacterModule units, MovementSystem movement, CombatService combat,
    Action<PlaintextPacket> send, ISessionLogSink? log)
{
    public static bool Enabled => Environment.GetEnvironmentVariable("AMBERLINE_TD") == "1";

    private readonly Position2[] _anchors = Points(Setting("PATH", ""));
    private readonly int _count = int.Parse(Setting("COUNT", "20"), CultureInfo.InvariantCulture);
    private readonly double _gap = double.Parse(Setting("GAP", "0.5"), CultureInfo.InvariantCulture);
    private readonly double _start = double.Parse(Setting("START", "5"), CultureInfo.InvariantCulture);
    private readonly double _health = double.Parse(Setting("HEALTH", "400"), CultureInfo.InvariantCulture);
    private readonly string[] _enemies = Setting("ENEMIES", "Red_Minion_Basic").Split(',');
    private readonly List<Entity> _walkers = [];
    private readonly List<Entity> _towers = [];
    private List<Position2> _route = [];
    private double _next, _report;
    private int _spawned, _leaked, _killed, _quest;
    private bool _started;

    public void Tick(double now)
    {
        if (!units.IsBound || now < _start) return;
        if (!_started) Start(now);
        for (var index = _walkers.Count - 1; index >= 0; index--)
        {
            var walker = _walkers[index];
            if (!walker.Alive) { _killed++; _walkers.RemoveAt(index); continue; }
            var end = _route[^1] - walker.Position;
            if (walker.Waypoints.Count > 0 && end.X * end.X + end.Z * end.Z > 150 * 150) continue;
            _leaked++;
            _walkers.RemoveAt(index);
            combat.Kill(walker);
        }
        while (_walkers.Count < _count && now >= _next)
        {
            _next = Math.Max(_next, now - 1.0) + _gap;
            Spawn();
        }
        foreach (var tower in _towers) Shoot(tower);
        if (now < _report) return;
        _report = now + 5.0;
        send(DominionPackets.QuestUpdate(900, DominionPackets.PrimaryQuest, _quest++ == 0 ? DominionPackets.QuestAdd : DominionPackets.QuestAdd, false,
            $"Wave 1/40   Lives {100 - _leaked}", "Tower defense prototype", $"Kills {_killed}"));
        log?.Write("GAMEPLAY", "INFO", "td.report", new Dictionary<string, object?>
        {
            ["at"] = now, ["alive"] = _walkers.Count, ["spawned"] = _spawned, ["killed"] = _killed, ["leaked"] = _leaked, ["towers"] = _towers.Count,
        });
    }

    private void Start(double now)
    {
        _started = true;
        _next = now;
        world.AddTimedVisionBubble(Team.Order, _anchors[_anchors.Length / 2], 20000, 25000, revealStealth: true);
        var scout = new Entity(0, EntityKind.Monster, UnitType.Monster, Team.Chaos, _anchors[0]) { Radius = 35 };
        _route = [_anchors[0]];
        foreach (var anchor in _anchors.Skip(1))
        {
            _route.AddRange(movement.PlanOrder(scout, anchor).Path.Skip(1));
            scout.Position = anchor;
        }
        foreach (var text in Setting("TOWERS", "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = text.Split('@');
            if (units.SpawnEncounterUnit(parts[0], Points(parts[1])[0], Team.Order) is not { } tower) continue;
            tower.Speed = 0;
            tower.HealthBarHidden = true;
            tower.AttackRange = Math.Max(tower.AttackRange, 550);
            _towers.Add(tower);
        }
        log?.Write("GAMEPLAY", "INFO", "td.start", new Dictionary<string, object?> { ["route"] = _route.Count, ["towers"] = _towers.Count });
    }

    private void Spawn()
    {
        var skin = _enemies[_spawned++ % _enemies.Length];
        if (units.SpawnEncounterUnit(skin, _route[0], Team.Chaos) is not { } unit) return;
        unit.MaxHealth = unit.Health = _health;
        units.Buffs?.SetSpawnStatuses(unit, [Amberline.Scripting.BuildingBlocks.Runtime.BbSetStatus.SetGhosted]);
        var path = movement.InstallPath(unit, _route);
        send(VisionPackets.WaypointList(unit.NetId, path, checked((uint)world.Clock.SyncId())));
        _walkers.Add(unit);
    }

    private void Shoot(Entity tower)
    {
        if (tower.AttackCooldown > 0.0) return;
        // The enemy furthest along: the list keeps the order of the spawns.
        var target = _walkers.FirstOrDefault(walker => walker.Alive && Within(tower, walker));
        if (target is not null) combat.QueueBasicAttack(tower, target);
    }

    private static bool Within(Entity tower, Entity walker)
    {
        var delta = tower.Position - walker.Position;
        return delta.X * delta.X + delta.Z * delta.Z <= tower.AttackRange * tower.AttackRange;
    }

    private static string Setting(string name, string absent) =>
        Environment.GetEnvironmentVariable("AMBERLINE_TD_" + name) is { Length: > 0 } value ? value : absent;

    private static Position2[] Points(string text) => text.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(pair =>
    {
        var xz = pair.Split(',');
        return new Position2(double.Parse(xz[0], CultureInfo.InvariantCulture), double.Parse(xz[1], CultureInfo.InvariantCulture));
    }).ToArray();
}

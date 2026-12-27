using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;
using Amberline.Simulation.Combat;
using Amberline.Scripting.BuildingBlocks.Runtime;

namespace Amberline.Simulation.Maps.TowerDefense;

/// <summary>
/// NOT RETAIL, personal project: the tower defense mode, switched on by AMBERLINE_TD=1 on a map that ships a TowerDefense.txt. It walks the
/// enemies along their lane, keeps the gold and the events, and runs the modules (rules, towers, champion); see INTERFACES.md.
/// </summary>
internal sealed class TowerDefenseMode : ITowerDefenseGame
{
    /// <summary>How close to the end of its lane an enemy has got through.</summary>
    private const double LeakDistance = 150.0;
    /// <summary>A stopped enemy (stun, knock-back) is sent on its way again after this many seconds.</summary>
    private const double ResumeDelay = 0.25;

    private readonly IReadOnlyList<ITowerDefenseModule> _modules;
    private readonly List<TowerDefenseEnemy> _enemies = [];
    private readonly Dictionary<uint, TowerDefenseEnemy> _byUnit = [];
    private readonly Dictionary<uint, double> _stopped = [];
    private readonly HashSet<Entity> _towers = [];
    /// <summary>How long a line stays before it changes: the client keeps for good a quest that is hidden while it still comes in.</summary>
    private const double LineSeconds = 3.0;
    private readonly Dictionary<(int Key, int? Player), Line> _lines = [];
    private uint _quest = 900;
    private readonly CardDesk _cards;
    private readonly double _start;
    private readonly HashSet<TowerDefensePlayer> _dead = [];
    private List<TowerDefensePlayer> _players = [];
    private bool _dressed, _started;

    public TowerDefenseMode(TowerDefenseEngine engine, TowerDefenseMap map, IReadOnlyList<ITowerDefenseModule> modules, double start = 3.0)
    {
        (Engine, Map, _modules, _start) = (engine, map, modules, start);
        _cards = new CardDesk(engine);
        engine.PanelHeard += _cards.Hear;
        var died = engine.Combat.UnitDied;
        engine.Combat.UnitDied = (unit, killer) => { died?.Invoke(unit, killer); OnDied(unit, killer); };
        var dealt = engine.Combat.DamageDealt;
        engine.Combat.DamageDealt = (source, target, amount, kind, time) => { dealt?.Invoke(source, target, amount, kind, time); OnDamaged(source, target, amount); };
    }

    public static bool Enabled => Environment.GetEnvironmentVariable("AMBERLINE_TD") == "1";

    public TowerDefenseEngine Engine { get; }
    public TowerDefenseMap Map { get; }
    public double Now { get; private set; }
    public IReadOnlyList<TowerDefensePlayer> Players => _players;
    public IReadOnlyList<TowerDefenseEnemy> Enemies => _enemies;
    public ICollection<Entity> Towers => _towers;

    public event Action<int>? WaveStarted;
    public event Action<int>? WaveEnded;
    public event Action<bool>? GameEnded;
    public event Action<TowerDefenseEnemy, Entity?>? EnemyKilled;
    public event Action<TowerDefenseEnemy>? EnemyLeaked;
    public event Action<TowerDefenseEnemy, Entity, double, TowerDefenseSource>? EnemyDamaged;

    public void RaiseWaveStarted(int wave) => WaveStarted?.Invoke(wave);
    public void RaiseWaveEnded(int wave) => WaveEnded?.Invoke(wave);
    public void RaiseGameEnded(bool won) => GameEnded?.Invoke(won);

    public void Tick(double now)
    {
        Now = now;
        if (!Engine.Units.IsBound) return;
        // At once, for the client not to show the seat's champion while the mode waits.
        if (!_dressed)
        {
            _dressed = true;
            foreach (var hero in Engine.World.Heroes().Where(hero => hero.OwnerNetId == 0).ToArray()) Hero.PlayerUnit.Wear(Engine, hero);
        }
        if (now < _start) return;
        foreach (var line in _lines.Values) Refresh(line);
        if (!_started) Start();
        foreach (var player in _players)
        {
            // The engine revives everybody at the left side's fountain: each champion goes back to its own lane.
            if (player.Champion.Alive && _dead.Remove(player)) Place(player);
            else if (!player.Champion.Alive) _dead.Add(player);
            Stand(player.Champion);
        }
        Walk();
        foreach (var module in _modules) module.Tick(now);
    }

    /// <summary>
    /// A unit with nothing to do stays where its player left it: the engine's idle champion would run after the enemies down their path.
    /// The hold lasts until the player's next order.
    /// </summary>
    private static void Stand(Entity champion)
    {
        if (champion is { Alive: true, HeroHold: false, HeroAutoAcquire: true, AttackTarget: null, AttackMoveGoal: null, HeroPursuit: null, Waypoints.Count: 0 })
            champion.HeroHold = true;
    }

    private void Start()
    {
        _started = true;
        _players = Engine.World.Heroes().Where(hero => hero.OwnerNetId == 0)
            .Select((hero, index) => new TowerDefensePlayer(index, index % Map.Lanes.Count, hero)).ToList();
        // The whole map stays in sight: a tower defense hides nothing.
        Engine.World.AddTimedVisionBubble(Team.Order, new Position2(6477, 6424), 20000, 25000, revealStealth: true);
        Engine.Combat.ExperienceHeld = true;
        Engine.Input += (_, packet) => Hero.PlayerUnit.IsSummonerCast(packet);
        foreach (var player in _players)
        {
            Hero.PlayerUnit.Settle(Engine, player.Champion);
            Place(player);
        }
        for (var lane = 0; lane < Map.Lanes.Count; lane++) ShowNexus(lane, 1);
        foreach (var module in _modules) module.Start(this);
        Engine.Log?.Write("GAMEPLAY", "INFO", "td.start", new Dictionary<string, object?> { ["players"] = _players.Count, ["lanes"] = Map.Lanes.Count });
    }

    /// <summary>
    /// Puts a champion back on its own lane, its player's camera with it: at the start and at a return from death the client looks at the
    /// left side's fountain.
    /// </summary>
    private void Place(TowerDefensePlayer player)
    {
        var at = Map.Lanes[player.Lane].Hero;
        var away = player.Champion.Position - at;
        if (away.X * away.X + away.Z * away.Z < 500 * 500) return;
        Engine.Units.RunLevelBlock("BBTeleportToPosition", new BbTable { ["OwnerVar"] = "Champion", ["CastPositionName"] = "Lane" },
            new BbTable { ["Champion"] = player.Champion, ["Lane"] = new BbTable { ["x"] = at.X, ["y"] = 0.0, ["z"] = at.Z } }, player.Champion);
        FocusCamera(player.Champion);
    }

    /// <summary>Centres the champion's own client on it, as the start burst does: the tiny travel time snaps, zero would divide by zero.</summary>
    private void FocusCamera(Entity champion)
    {
        var at = champion.Position;
        Engine.SendTo(champion, CombatPackets.MoveCameraToPoint(champion.NetId, new Position3(at.X, Engine.Height(at), at.Z), travelTime: 0.001f));
    }

    /// <summary>Moves the enemies' progress on, sends stopped ones back on their way and takes out those that got through.</summary>
    private void Walk()
    {
        for (var index = _enemies.Count - 1; index >= 0; index--)
        {
            // A leak's listeners may spawn or kill others.
            if (index >= _enemies.Count) continue;
            var enemy = _enemies[index];
            var lane = Map.Lanes[enemy.Spawn.Lane];
            enemy.Progress = lane.Progress(enemy.Unit.Position, enemy.Progress);
            if (enemy.Progress >= lane.Total - LeakDistance)
            {
                Forget(enemy);
                Engine.Combat.Kill(enemy.Unit);
                EnemyLeaked?.Invoke(enemy);
                continue;
            }
            if (enemy.Unit.Waypoints.Count > 0) _stopped.Remove(enemy.Unit.NetId);
            else if (!_stopped.TryGetValue(enemy.Unit.NetId, out var since)) _stopped[enemy.Unit.NetId] = Now;
            else if (Now - since >= ResumeDelay)
            {
                _stopped.Remove(enemy.Unit.NetId);
                Send(enemy);
            }
        }
        _enemies.Sort((a, b) => Share(b).CompareTo(Share(a)));
    }

    private double Share(TowerDefenseEnemy enemy) => enemy.Progress / Map.Lanes[enemy.Spawn.Lane].Total;

    public TowerDefenseEnemy? Spawn(TowerDefenseSpawn spawn)
    {
        var lane = Map.Lanes[spawn.Lane];
        // A name without a character record would stop the match.
        if (!GameData.Default.HasCharacterData(spawn.Skin))
        {
            Engine.Log?.Write("GAMEPLAY", "ERROR", "td.unknown-skin", new Dictionary<string, object?> { ["skin"] = spawn.Skin, ["kind"] = spawn.Kind });
            return null;
        }
        // The raven's own script is Anivia's Rebirth, which expects a champion with its spells.
        var body = spawn.Skin == "SwainRaven" ? Engine.Units.Buffs?.SpawnModelOnly(spawn.Skin, lane.At(spawn.From), Team.Chaos)
            : Engine.Units.SpawnEncounterUnit(spawn.Skin, lane.At(spawn.From), Team.Chaos);
        if (body is not { } unit) return null;
        unit.MaxHealth = unit.Health = spawn.Health;
        unit.Speed = spawn.Speed;
        unit.Armor = spawn.Armor;
        unit.SpellBlock = spawn.MagicResist;
        unit.ResistanceBaseline = (spawn.Armor, spawn.MagicResist);
        unit.TakenAsChampion = true;
        Engine.Units.Buffs?.SetSpawnStatuses(unit, [Amberline.Scripting.BuildingBlocks.Runtime.BbSetStatus.SetGhosted]);
        var enemy = new TowerDefenseEnemy(unit, spawn);
        _enemies.Add(enemy);
        _byUnit[unit.NetId] = enemy;
        Send(enemy);
        return enemy;
    }

    private void Send(TowerDefenseEnemy enemy)
    {
        var route = Engine.Movement.InstallPath(enemy.Unit, Map.Lanes[enemy.Spawn.Lane].Ahead(enemy.Unit.Position, enemy.Progress));
        Engine.Send(VisionPackets.WaypointList(enemy.Unit.NetId, route, checked((uint)Engine.World.Clock.SyncId())));
    }

    private void Forget(TowerDefenseEnemy enemy)
    {
        _enemies.Remove(enemy);
        _byUnit.Remove(enemy.Unit.NetId);
        _stopped.Remove(enemy.Unit.NetId);
    }

    private void OnDied(Entity unit, Entity? killer)
    {
        if (EnemyOf(unit) is not { } enemy) return;
        Forget(enemy);
        // The engine credits champions only: the last hit, told before the death, also knows the towers.
        EnemyKilled?.Invoke(enemy, enemy.LastHit ?? killer);
    }

    private void OnDamaged(Entity source, Entity target, double amount)
    {
        if (EnemyOf(target) is not { } enemy) return;
        var owner = source.OwnerNetId != 0 ? Engine.World.Get(source.OwnerNetId) ?? source : source;
        var kind = _towers.Contains(owner) ? TowerDefenseSource.Tower : PlayerOf(owner) is not null ? TowerDefenseSource.Champion : TowerDefenseSource.Other;
        if (kind != TowerDefenseSource.Other) enemy.LastHit = owner;
        EnemyDamaged?.Invoke(enemy, owner, amount, kind);
    }

    public TowerDefenseEnemy? EnemyOf(Entity unit) => _byUnit.GetValueOrDefault(unit.NetId);
    public TowerDefensePlayer? PlayerOf(Entity unit) => _players.Find(player => ReferenceEquals(player.Champion, unit));

    public double Gold(TowerDefensePlayer player) => player.Champion.Gold;

    public bool TrySpend(TowerDefensePlayer player, double amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (player.Champion.Gold < amount) return false;
        player.Champion.Gold -= amount;
        Engine.Combat.ReplicateGold(player.Champion);
        return true;
    }

    public void Give(TowerDefensePlayer player, double amount, Entity? from = null)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        Engine.Combat.AwardHeroGold(player.Champion, amount, from);
    }

    public void Ask(TowerDefensePlayer player, object owner, string title, IReadOnlyList<PanelCard> cards, Action<int> picked, string? button = null) =>
        _cards.Ask(player.Champion, owner, title, cards, picked, button);

    public void Withdraw(TowerDefensePlayer player, object owner) => _cards.Withdraw(player.Champion, owner);

    public void ShowNexus(int lane, double share)
    {
        var at = Map.Lanes[lane].Nexus;
        var nexus = Engine.World.Entities.Values.Where(unit => unit.Kind == EntityKind.Nexus)
            .MinBy(unit => (unit.Position.X - at.X) * (unit.Position.X - at.X) + (unit.Position.Z - at.Z) * (unit.Position.Z - at.Z));
        if (nexus is null) return;
        // The client draws the bar over the map file's mMaxHP, whatever the tutorial's own value the server read.
        nexus.MaxHealth = NexusBar;
        nexus.BuildingHealthRegenEnabled = false;
        Engine.Combat.ShowHealth(nexus, Math.Max(1, NexusBar * Math.Clamp(share, 0, 1)));
    }

    private const double NexusBar = 5500;      // LEVELS/Map3 ObjectCFG, HQ_T1 and HQ_T2

    private readonly Dictionary<TowerDefensePlayer, (PanelStatus? Status, double At)> _status = [];

    public void ShowStatus(TowerDefensePlayer player, PanelStatus? status)
    {
        if (_status.TryGetValue(player, out var shown) && Now - shown.At < 10)
        {
            var same = shown.Status is null || status is null ? shown.Status == status
                : shown.Status with { Seconds = null } == status with { Seconds = null } && (shown.Status.Seconds, status.Seconds) switch
                {
                    (null, null) => true,
                    ({ } then, { } left) => Math.Abs(then - (Now - shown.At) - left) < 0.5,
                    _ => false,
                };
            if (same) return;
        }
        _status[player] = (status, Now);
        Engine.PanelLine?.Invoke(player.Champion, CardPanel.Bar(status));
    }

    public void ShowLine(int key, string title, string detail = "", TowerDefensePlayer? only = null)
    {
        if (!_lines.TryGetValue((key, only?.Index), out var line)) _lines[(key, only?.Index)] = line = new Line(only);
        (line.Title, line.Detail) = (title, detail);
        Refresh(line);
    }

    private void Refresh(Line line)
    {
        if (line.Shown == (line.Title, line.Detail) || line.Quest != 0 && Now < line.Since + LineSeconds) return;
        // The client keeps a quest's first text: a changed line is a new quest in the old one's place.
        if (line.Quest != 0) Tell(DominionPackets.QuestUpdate(line.Quest, DominionPackets.PrimaryQuest, DominionPackets.QuestHide, false));
        line.Shown = (line.Title, line.Detail);
        line.Since = Now;
        line.Quest = line.Title.Length == 0 ? 0 : ++_quest;
        if (line.Quest != 0) Tell(DominionPackets.QuestUpdate(line.Quest, DominionPackets.PrimaryQuest, DominionPackets.QuestAdd, false, line.Title, line.Detail, ""));

        void Tell(PlaintextPacket packet)
        {
            if (line.Only is null) Engine.Send(packet);
            else Engine.SendTo(line.Only.Champion, packet);
        }
    }

    private sealed class Line(TowerDefensePlayer? only)
    {
        public TowerDefensePlayer? Only { get; } = only;
        public string Title { get; set; } = "";
        public string Detail { get; set; } = "";
        public (string Title, string Detail) Shown { get; set; } = ("", "");
        public uint Quest { get; set; }
        public double Since { get; set; }
    }
}

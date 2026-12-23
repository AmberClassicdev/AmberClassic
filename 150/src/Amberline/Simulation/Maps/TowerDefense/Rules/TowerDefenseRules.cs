using System.Runtime.CompilerServices;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Simulation.Maps.TowerDefense.Rules;

/// <summary>
/// Plays a <see cref="TdMatch"/> in the game: its orders become enemies on the lanes, gold and the lines at the right of the screen, and the
/// deaths and leaks go back to it. AMBERLINE_TD_DIFFICULTY is easy, normal (the default), hard or extreme; AMBERLINE_TD_MODE is coop (the
/// default) or duel; AMBERLINE_TD_WAVE starts at a later wave, to look at it.
/// </summary>
internal sealed class TowerDefenseRules : ITowerDefenseModule, ITdGold
{
    private const int WaveLine = 0;
    private const int LivesLine = 1;
    private const double BoxSeconds = 6.0;
    private const double HealSeconds = 1.0;

    /// <summary>The character of each enemy: its look only, its numbers are the kind's.</summary>
    private static readonly Dictionary<string, string> Skins = new(StringComparer.Ordinal)
    {
        [TdEnemyKinds.Grunt] = "Red_Minion_Basic",
        [TdEnemyKinds.Runner] = "GiantWolf",
        [TdEnemyKinds.Swarmling] = "EliseSpiderling",
        [TdEnemyKinds.Armored] = "Golem",
        [TdEnemyKinds.Warded] = "MalzaharVoidling",
        [TdEnemyKinds.Phantom] = "TwistedBlueWraith",
        [TdEnemyKinds.Flyer] = "SwainRaven",
        [TdEnemyKinds.Mender] = "Red_Minion_Wizard",
        [TdEnemyKinds.Carrier] = "Red_Minion_MechCannon",
        [TdEnemyKinds.BossJuggernaut] = "AncientGolem",
        [TdEnemyKinds.BossBroodmother] = "TT_Spiderboss",
        [TdEnemyKinds.BossShade] = "Ghast",
        [TdEnemyKinds.BossTitan] = "Dragon",
    };

    private static readonly ConditionalWeakTable<TowerDefenseEnemy, object> PhaseTraits = [];

    private readonly Dictionary<int, TowerDefenseEnemy> _enemies = [];
    private readonly Dictionary<TowerDefenseEnemy, int> _ids = [];
    // Where an enemy died: its cargo and its summons start there.
    private readonly Dictionary<int, double> _died = [];
    private readonly List<(int Id, TowerDefenseEnemy Enemy, bool Leaked)> _gone = [];
    private ITowerDefenseGame _game = null!;
    private TdMatch _match = null!;
    private double _last, _nextHeal, _nextLines;
    private double? _boxUntil;
    private int _warned = -1;

    /// <summary>What an enemy is now, a boss's phases included: a cloaked one is only for what reveals, a flying one not for ground strikes.</summary>
    public static TdTraits TraitsOf(TowerDefenseEnemy enemy) =>
        TdEnemyKinds.Get(enemy.Spawn.Kind).Traits | (PhaseTraits.TryGetValue(enemy, out var added) ? (TdTraits)added : TdTraits.None);

    public void Start(ITowerDefenseGame game)
    {
        _game = game;
        _last = game.Now;
        var difficulty = TdDifficulty.All.FirstOrDefault(each => string.Equals(each.Id.ToString(), Setting("DIFFICULTY"), StringComparison.OrdinalIgnoreCase))
            ?? TdDifficulty.Normal;
        var mode = string.Equals(Setting("MODE"), "duel", StringComparison.OrdinalIgnoreCase) ? TdMode.Duel : TdMode.Coop;
        foreach (var player in game.Players)
        {
            player.Champion.Gold = TdBalance.StartingGold;
            game.Engine.Combat.ReplicateGold(player.Champion);
        }

        _match = new TdMatch(mode, difficulty, game.Players.Count, game.Map.Lanes.Count, this,
            int.TryParse(Setting("WAVE"), out int wave) ? wave : 1);
        game.Engine.PanelHeard += Hear;
        game.EnemyKilled += (enemy, _) => Gone(enemy, leaked: false);
        game.EnemyLeaked += enemy => Gone(enemy, leaked: true);
    }

    /// <summary>The game's difficulty, its number of waves included; read it after <see cref="Start"/>.</summary>
    public TdDifficulty Difficulty => _match.Difficulty;

    public double Gold(int player) => _game.Gold(_game.Players[player]);

    public void Change(int player, double change, TdGoldReason reason, int? enemy = null)
    {
        var seat = _game.Players[player];
        if (change < 0)
        {
            if (!_game.TrySpend(seat, -change))
                throw new InvalidOperationException($"Player {player} does not have {-change} gold.");
            return;
        }

        _game.Give(seat, change, enemy is { } id && _enemies.TryGetValue(id, out var from) ? from.Unit : null);
    }

    public void Tick(double now)
    {
        double seconds = now - _last;
        _last = now;
        // Told here and not from the kill itself, which may be in the middle of a spell's strike on several units.
        foreach (var (id, enemy, leaked) in _gone.ToArray())
        {
            _died[id] = enemy.Progress;
            if (leaked)
                _match.EnemyLeaked(id);
            else
                _match.EnemyKilled(id);
            Obey();
            _enemies.Remove(id);
            _ids.Remove(enemy);
            _died.Remove(id);
        }

        _gone.Clear();
        foreach (var (id, enemy) in _enemies.ToArray())
        {
            if (TdEnemyKinds.Get(enemy.Spawn.Kind).Phases.Count > 0 && enemy.Unit.Alive)
                _match.EnemyHealth(id, enemy.Unit.Health / enemy.Unit.MaxHealth);
        }

        _match.Tick(seconds);
        Obey();
        if (now >= _nextHeal)
        {
            _nextHeal = now + HealSeconds;
            Heal();
        }

        ShowState(now);
    }

    /// <summary>
    /// What a player types in the chat: "!wave" calls the next wave, "!give 2 100" gives player 2 a hundred gold, "!send runners" buys monsters for
    /// the other side of a duel. A line that asks for something impossible is taken all the same, and changes nothing.
    /// </summary>
    private bool Hear(Entity champion, string line)
    {
        if (_game.PlayerOf(champion) is not { } player)
            return false;
        string[] words = line.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        bool done;
        switch (words)
        {
            case ["!wave"]:
                done = _match.TryCallWave();
                break;
            case ["!give", var to, var amount] when int.TryParse(to, out int seat) && int.TryParse(amount, out int gold):
                done = seat >= 1 && seat <= _match.Players && _match.TryGive(player.Index, seat - 1, gold);
                break;
            case ["!send", var what] when TdSend.All.Any(send => send.Id == "send_" + what):
                done = _match.TrySend(player.Index, "send_" + what);
                break;
            default:
                return false;
        }

        Log("td.command", ("player", player.Index), ("line", line), ("done", done));
        Obey();
        return true;
    }

    private void Gone(TowerDefenseEnemy enemy, bool leaked)
    {
        if (_ids.TryGetValue(enemy, out int id))
            _gone.Add((id, enemy, leaked));
    }

    private void Obey()
    {
        for (var orders = _match.TakeOrders(); orders.Count > 0; orders = _match.TakeOrders())
        {
            foreach (var order in orders)
                Obey(order);
        }
    }

    private void Obey(TdOrder order)
    {
        switch (order)
        {
            case TdSpawnOrder spawn:
                Spawn(spawn);
                break;
            case TdBossPhaseOrder phase when _enemies.TryGetValue(phase.Enemy, out var boss):
                boss.Unit.Speed = phase.Speed;
                PhaseTraits.AddOrUpdate(boss, phase.Traits);
                break;
            case TdWaveStarted { Field: 0 } wave:
                _game.RaiseWaveStarted(wave.Wave);
                Log("td.wave", ("wave", wave.Wave), ("gold", Math.Floor(Gold(0))), ("lives", _match.Lives(0)));
                break;
            case TdWaveEnded ended:
                _game.RaiseWaveEnded(ended.Wave);
                break;
            case TdMatchEnded end:
                _game.RaiseGameEnded(end.Winner is not null);
                ShowLives();
                ShowBox(_match.Mode == TdMode.Duel ? $"Player {end.Winner + 1} wins" : end.Winner is null ? "Defeat" : "Victory", $"Wave {end.Wave}");
                Log("td.end", ("wave", end.Wave), ("winner", end.Winner), ("lives", _match.Lives(0)));
                break;
        }
    }

    private void Spawn(TdSpawnOrder order)
    {
        double from = 0;
        if (order.Parent is { } parent)
            from = _died.TryGetValue(parent, out double at) ? at : _enemies.TryGetValue(parent, out var alive) ? alive.Progress : 0;
        // A released group is a file, not one pile.
        if (order.Parent is not null)
            from = Math.Max(0, from - 45 * (order.Enemy % 6));
        var enemy = _game.Spawn(new TowerDefenseSpawn(order.Kind.Id, Skins[order.Kind.Id], order.Lane, order.Health, order.Speed)
        {
            Armor = order.Kind.Armor,
            MagicResist = order.Kind.MagicResist,
            Lives = order.Kind.Lives,
            Bounty = order.Bounty,
            From = from,
        });
        if (enemy is null)
        {
            // Without its unit the wave would never end.
            Log("td.spawn-failed", ("kind", order.Kind.Id));
            _match.EnemyKilled(order.Enemy);
            return;
        }

        // The purse pays the gold; the character's own reward would come on top.
        enemy.Unit.GoldReward = 0;
        _enemies.Add(order.Enemy, enemy);
        _ids.Add(enemy, order.Enemy);
    }

    private void Heal()
    {
        foreach (var (_, healer) in _enemies)
        {
            var kind = TdEnemyKinds.Get(healer.Spawn.Kind);
            if (!kind.Is(TdTraits.Healer) || !healer.Unit.Alive)
                continue;
            foreach (var (_, other) in _enemies)
            {
                var away = other.Unit.Position - healer.Unit.Position;
                if (ReferenceEquals(other, healer) || !other.Unit.Alive || TraitsOf(other).HasFlag(TdTraits.Boss)
                    || away.X * away.X + away.Z * away.Z > kind.HealRadius * kind.HealRadius)
                    continue;
                other.Unit.Health = Math.Min(other.Unit.MaxHealth, other.Unit.Health + other.Unit.MaxHealth * kind.HealPerSecond * HealSeconds);
            }
        }
    }

    /// <summary>
    /// The wave and the lives stay at the right of the screen; a change there makes the client announce it, so at most one a second. The countdown
    /// is the box's (<see cref="ShowBox"/>), ten seconds before a wave.
    /// </summary>
    private void ShowState(double now)
    {
        if (_match.State != TdMatchState.Playing)
            return;
        if (now >= _nextLines)
        {
            _nextLines = now + 1.0;
            ShowLives();
            _game.ShowLine(WaveLine, WaveName);
        }

        if (_match.SecondsToNextWave is <= 10 && _warned != _match.Wave)
        {
            _warned = _match.Wave;
            ShowBox($"Wave {_match.Wave + 1} in 10 seconds", string.Join(", ", _match.NextWave.Select(group => group.Kind).Distinct().Select(NameOf)));
        }

        if (_boxUntil is { } until && now >= until)
        {
            _boxUntil = null;
            _game.Engine.Send(TutorialPackets.Header(TutorialPackets.HideObjectiveTextOpcode));
        }
    }

    private void ShowLives() => _game.ShowLine(LivesLine,
        _match.Mode == TdMode.Duel ? $"Lives {_match.Lives(0)} - {_match.Lives(1)}" : $"Lives {_match.Lives(0)}");

    private string WaveName => _match.Wave == 0 ? "Get ready" : _match.Endless ? $"Wave {_match.Wave}" : $"Wave {_match.Wave} / {_match.Difficulty.Waves}";

    private static string NameOf(string kind) => kind switch
    {
        TdEnemyKinds.Grunt => "grunts",
        TdEnemyKinds.Runner => "fast",
        TdEnemyKinds.Swarmling => "swarm",
        TdEnemyKinds.Armored => "armored",
        TdEnemyKinds.Warded => "magic resistant",
        TdEnemyKinds.Phantom => "invisible",
        TdEnemyKinds.Flyer => "flying",
        TdEnemyKinds.Mender => "healers",
        TdEnemyKinds.Carrier => "carriers",
        _ => "BOSS",
    };

    /// <summary>The tutorial's objective box, at the top of the screen. The 1.0.0.150 client fades its text out by itself and leaves it empty.</summary>
    private void ShowBox(string title, string detail)
    {
        _boxUntil = _game.Now + BoxSeconds;
        _game.Engine.Send(TutorialPackets.Text(TutorialPackets.ShowObjectiveTextOpcode, $"{title}\n{detail}"));
    }

    private void Log(string name, params (string Key, object? Value)[] fields) =>
        _game.Engine.Log?.Write("GAMEPLAY", "INFO", name, fields.ToDictionary(field => field.Key, field => field.Value));

    private static string? Setting(string name) => Environment.GetEnvironmentVariable("AMBERLINE_TD_" + name);
}

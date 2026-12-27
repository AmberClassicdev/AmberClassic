using System.Runtime.CompilerServices;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Simulation.Maps.TowerDefense.Rules;

/// <summary>
/// Plays a <see cref="TdMatch"/> in the game: its orders become enemies on the lanes, gold and the status line of each player, and the
/// deaths and leaks go back to it. AMBERLINE_TD_DIFFICULTY is easy, normal (the default), hard or extreme; AMBERLINE_TD_MODE is coop (the
/// default) or duel; AMBERLINE_TD_WAVE starts at a later wave, to look at it.
/// </summary>
internal sealed class TowerDefenseRules : ITowerDefenseModule, ITdGold
{
    private const int WaveLine = 1;
    private const int WarningLine = 2;
    private const int MutationLine = 3;
    /// <summary>How many waves ahead the first cloaked enemies are announced: a tower that reveals them is bought or built up in time.</summary>
    private const int WarningWaves = 3;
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

    /// <summary>The picture of each bet's card; 150/tools/towerdefense/champions/icons.py makes them ones the panel can draw.</summary>
    private static readonly Dictionary<string, string> BetIcons = new(StringComparer.Ordinal)
    {
        ["swift"] = "Spells/Icons2D/Summoner_haste.dds",
        ["regenerating"] = "Spells/Icons2D/Regeneration_Sigil.dds",
        ["plated"] = "Spells/Icons2D/Armordillo_ScaledPlating.dds",
        ["enchanted"] = "Spells/Icons2D/Averdrian_AstralBarrier.dds",
        ["stubborn"] = "Spells/Icons2D/SummonerCleanse.dds",
    };

    private static readonly ConditionalWeakTable<TowerDefenseEnemy, object> PhaseTraits = [];

    private readonly Dictionary<int, TowerDefenseEnemy> _enemies = [];
    private readonly Dictionary<TowerDefenseEnemy, int> _ids = [];
    // Where an enemy died: its cargo and its summons start there.
    private readonly Dictionary<int, double> _died = [];
    private readonly List<(int Id, TowerDefenseEnemy Enemy, bool Leaked)> _gone = [];
    private ITowerDefenseGame _game = null!;
    private TdMatch _match = null!;
    private TdSendMenu? _menu;
    private double _last, _nextHeal;
    private double? _boxUntil;
    private int _warned = -1;
    private int _firstCloaked;
    private TdMatchEnded? _end;

    /// <summary>What an enemy is now, a boss's phases included: a cloaked one is only for what reveals, a flying one not for ground strikes.</summary>
    public static TdTraits TraitsOf(TowerDefenseEnemy enemy) =>
        TdEnemyKinds.Get(enemy.Spawn.Kind).Traits | (PhaseTraits.TryGetValue(enemy, out var added) ? (TdTraits)added : TdTraits.None);

    public void Start(ITowerDefenseGame game)
    {
        _game = game;
        _last = game.Now;
        var difficulty = TdDifficulty.All.FirstOrDefault(each => string.Equals(each.Id.ToString(), Setting("DIFFICULTY"), StringComparison.OrdinalIgnoreCase))
            ?? TdDifficulty.Normal;
        double ground = TdGround.HealthFactor(game.Map);
        difficulty = difficulty with { HealthFactor = difficulty.HealthFactor * ground };
        Log("td.ground", ("factor", Math.Round(ground, 2)));
        var mode = string.Equals(Setting("MODE"), "duel", StringComparison.OrdinalIgnoreCase) ? TdMode.Duel : TdMode.Coop;
        foreach (var player in game.Players)
        {
            player.Champion.Gold = TdBalance.StartingGold;
            game.Engine.Combat.ReplicateGold(player.Champion);
        }

        _match = new TdMatch(mode, difficulty, game.Players.Count, game.Map.Lanes.Count, this,
            int.TryParse(Setting("WAVE"), out int wave) ? wave : 1,
            TdFeatures.Has(TdFeatures.Mutations) ? new TdMutations(TdFeatures.Seed) : null);
        _firstCloaked = Enumerable.Range(1, difficulty.Waves).FirstOrDefault(each =>
            TdWaves.Groups(each, difficulty, 1).Any(group => TdEnemyKinds.Get(group.Kind).Is(TdTraits.Cloaked)));
        if (mode == TdMode.Duel)
            _menu = new TdSendMenu(game, _match, _match.TrySend);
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
    /// What a player types in the chat: "!wave", the status line's button too, calls the next wave, goes on without an end after a victory, or
    /// opens a duel's shop of monsters; "!give 2 100" gives player 2 a hundred gold; "!send runners" buys monsters for the other side. A line that asks for something impossible is taken all the same, and changes nothing.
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
                done = _menu?.Toggle(player) ?? (_match.State == TdMatchState.Won ? _match.ContinueEndless() : _match.TryCallWave());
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
                Log("td.boss-phase", ("kind", boss.Spawn.Kind), ("health", Math.Round(boss.Unit.Health / boss.Unit.MaxHealth, 2)), ("speed", phase.Speed), ("traits", phase.Traits.ToString()));
                break;
            case TdMutationOffered offer:
                foreach (var player in _game.Players.Where(player => _match.FieldOf(player.Index) == offer.Field))
                    _game.Ask(player, this, $"Vague {offer.Wave} : tenter le pari ?", [Card(offer.Mutation)], slot =>
                    {
                        bool take = slot == 0;
                        Log("td.bet", ("player", player.Index), ("wave", offer.Wave), ("mutation", offer.Mutation.Id), ("take", take),
                            ("done", _match.AnswerMutation(player.Index, take)));
                        Obey();
                    }, button: "Refuser");
                break;
            case TdMutationSettled settled:
                foreach (var player in _game.Players.Where(player => _match.FieldOf(player.Index) == settled.Field))
                    _game.Withdraw(player, this);
                Log("td.mutation", ("field", settled.Field), ("wave", settled.Wave), ("mutation", settled.Mutation.Id), ("taken", settled.Taken));
                break;
            case TdWaveStarted { Field: 0 } wave:
                _game.RaiseWaveStarted(wave.Wave);
                _menu?.Refresh();
                Log("td.wave", ("wave", wave.Wave), ("gold", Math.Floor(Gold(0))), ("lives", _match.Lives(0)),
                    ("mutation", _match.MutationOf(0, wave.Wave)?.Id));
                break;
            case TdLivesChanged lives:
                // A duel's field is its lane; a coop's lives are common to every lane.
                for (int lane = 0; lane < _game.Map.Lanes.Count; lane++)
                {
                    if (_match.Mode == TdMode.Coop || lane == lives.Field)
                        _game.ShowNexus(lane, (double)lives.Lives / _match.Difficulty.Lives);
                }

                break;
            case TdWaveEnded ended:
                _game.RaiseWaveEnded(ended.Wave);
                break;
            case TdMatchEnded end:
                _end = end;
                _game.RaiseGameEnded(end.Winner is not null);
                _menu?.Refresh();
                ShowBox(_match.Mode == TdMode.Duel ? $"Joueur {end.Winner + 1} gagne" : end.Winner is null ? "Perdu" : "Victoire", $"Vague {end.Wave}");
                Log("td.end", ("wave", end.Wave), ("winner", end.Winner), ("lives", _match.Lives(0)));
                break;
        }
    }

    private static PanelCard Card(TdMutation mutation) => new(1, BetIcons[mutation.Id], $"Ennemis {mutation.Name}",
        $"{mutation.Effect}. Ils rapportent {(TdMutations.BountyFactor - 1) * 100:0} % d'or en plus.");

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
            Armor = order.Kind.Armor + (order.Mutation?.Armor ?? 0),
            MagicResist = order.Kind.MagicResist + (order.Mutation?.MagicResist ?? 0),
            ControlTaken = order.Mutation?.ControlTaken ?? 1,
            Regeneration = order.Mutation?.Regeneration ?? 0,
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
        foreach (var (_, enemy) in _enemies)
        {
            if (enemy.Spawn.Regeneration > 0 && enemy.Unit.Alive)
                enemy.Unit.Health = Math.Min(enemy.Unit.MaxHealth, enemy.Unit.Health + enemy.Unit.MaxHealth * enemy.Spawn.Regeneration * HealSeconds);
        }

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
    /// Each player's status line, the wave at the right of the screen (once a wave: the client announces each change there), and ten seconds
    /// before a wave the box that tells what comes.
    /// </summary>
    private void ShowState(double now)
    {
        foreach (var player in _game.Players)
            _game.ShowStatus(player, Status(player.Index));
        // That line takes only ASCII. It cuts a text at a comma. After the end it keeps the result, for the box goes away.
        foreach (var player in _game.Players)
        {
            if (_match.State != TdMatchState.Playing && _end is { } end)
                _game.ShowLine(WaveLine, Result(end, player.Index), only: player);
            else if (_match.Wave > 0)
                _game.ShowLine(WaveLine, WaveName, only: player);
        }
        _game.ShowLine(WarningLine, _match.Wave < _firstCloaked && _match.Wave >= _firstCloaked - WarningWaves
            ? $"Vague {_firstCloaked} : ennemis invisibles" : "", "Il faut une tour qui les revele.");
        foreach (var player in _game.Players)
        {
            int field = _match.FieldOf(player.Index);
            int wave = _match.MutationOf(field, _match.Wave) is null ? _match.Wave + 1 : _match.Wave;
            var mutation = _match.State == TdMatchState.Playing ? _match.MutationOf(field, wave) : null;
            _game.ShowLine(MutationLine, mutation is null ? "" : $"Vague {wave} : mutants {TdMutation.Plain(mutation.Name)}", TdMutation.Plain(mutation?.Effect ?? ""), only: player);
        }

        if (_match.SecondsToNextWave is <= 10 && _warned != _match.Wave)
        {
            _warned = _match.Wave;
            ShowBox($"Vague {_match.Wave + 1} dans 10 secondes", NextKinds);
        }

        if (_boxUntil is { } until && now >= until)
        {
            _boxUntil = null;
            _game.Engine.Send(TutorialPackets.Header(TutorialPackets.HideObjectiveTextOpcode));
        }
    }

    private PanelStatus Status(int player)
    {
        int field = _match.FieldOf(player);
        string lives = _match.Mode == TdMode.Duel ? $"Vies {_match.Lives(field)} (adversaire {_match.Lives(1 - field)})" : $"Vies {_match.Lives(field)}";
        return _match.State switch
        {
            TdMatchState.Won => new PanelStatus($"Victoire, vague {_match.Wave}", lives, Button: "Sans fin"),
            TdMatchState.Over => new PanelStatus(_end is { } end ? Result(end, player) : $"Fin, vague {_match.Wave}", lives),
            _ => new PanelStatus(WaveName, lives, _match.SecondsToNextWave is null ? "" : NextKinds, _match.SecondsToNextWave,
                _match.CanCallWave ? "Lancer" : _menu?.Offers(player) == true ? "Envoyer" : ""),
        };
    }

    private string Result(TdMatchEnded end, int player) =>
        $"{(end.Winner is { } winner && (_match.Mode == TdMode.Coop || winner == _match.FieldOf(player)) ? "Victoire" : "Perdu")} - vague {end.Wave}";

    private string WaveName => _match.Wave == 0 ? "Préparation" : _match.Endless ? $"Vague {_match.Wave}" : $"Vague {_match.Wave} / {_match.Difficulty.Waves}";

    /// <summary>A boss first, and three at most: the status line has 128 bytes.</summary>
    private string NextKinds => string.Join(", ", _match.NextWave.Select(group => TdEnemyKinds.Get(group.Kind)).OrderByDescending(kind => kind.Is(TdTraits.Boss))
        .Select(kind => NameOf(kind.Id)).Distinct().Take(3));

    /// <summary>Without accents, for the box takes only ASCII.</summary>
    private static string NameOf(string kind) => kind switch
    {
        TdEnemyKinds.Grunt => "soldats",
        TdEnemyKinds.Runner => "rapides",
        TdEnemyKinds.Swarmling => "essaim",
        TdEnemyKinds.Armored => "en armure",
        TdEnemyKinds.Warded => "anti-magie",
        TdEnemyKinds.Phantom => "invisibles",
        TdEnemyKinds.Flyer => "volants",
        TdEnemyKinds.Mender => "soigneurs",
        TdEnemyKinds.Carrier => "porteurs",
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

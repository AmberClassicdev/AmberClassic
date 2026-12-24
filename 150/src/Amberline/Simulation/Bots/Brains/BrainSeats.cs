// Ported in part from the Sundial server (src/core/game_brain.cpp), https://git.riotzed.com/RiotZed/server-public
// Copyright (c) 2026 the Sundial authors. MIT License: see Brains/LICENSE-Sundial.txt.
using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Network.Sessions;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Minions;
using Amberline.Simulation.Spells;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL. Runs brains on bot seats (Sundial's GameState brain host). Every <see cref="DecisionSeconds"/>, staggered by seat, it
/// builds each brain seat's <see cref="Observation"/> from what that seat's team sees, asks the brain, and sends every act through
/// <see cref="Send"/>: the seat's own client path, so the session's gate and the server's handlers judge it exactly as a player's
/// click. The seat is released from Bot.luaobj (<see cref="BotController.SetSeatScripted"/>) while its brain plays it.
/// </summary>
public sealed class BrainSeats
{
    /// <summary>A decision about every tenth of a second (Sundial's kBrainPeriod, 3 of its 30 Hz ticks).</summary>
    public const double DecisionSeconds = 0.1;

    private readonly WorldState _world;
    private readonly CombatService _combat;
    private readonly SpellSystem _spells;
    private readonly WaveScheduler? _waves;
    private readonly BotController? _bots;
    private readonly Func<SessionParticipant, Entity, bool> _sees;
    private readonly Dictionary<ulong, Seat> _seats = new();
    private readonly List<BrainAction> _acts = new();

    /// <summary>
    /// Sends one act's plaintext through the seat's client path and answers whether the server took it (the headless match: the
    /// session's wire boundary, as <c>PilotTutorial</c> does).
    /// </summary>
    public required Func<SessionParticipant, byte[], bool> Send { get; init; }

    /// <summary>
    /// NOT RETAIL (Amber Classic): a brain's team chat line, sent as the seat's own (channel 5, team); none: the brains stay silent.
    /// </summary>
    public Action<SessionParticipant, string, bool>? Say { get; init; }
    private readonly Dictionary<Team, TeamVoice> _voices = new();
    // Amber Classic (owner, 17 December 2026: the bots taunt a little in /all when they kill a person, and thank a "gj" / "gg"): lines due
    // later (a second or three, as a player types), the persons alive last step, each seat's kills last step.
    private readonly List<(Seat Seat, string Text, bool All, double Due)> _replies = new();
    private readonly Dictionary<ulong, bool> _peopleAlive = new();
    private readonly Dictionary<Seat, int> _kills = new();
    private readonly Dictionary<Seat, double> _tauntedAt = new();
    private int _turn;
    private readonly Dictionary<Seat, double> _killedAt = new();
    private static readonly System.Text.RegularExpressions.Regex GoodGame = new(
        @"(^|[^a-z])(gg+|gg ?wp|good game)([^a-z]|$)",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    private static readonly System.Text.RegularExpressions.Regex Praise = new(
        @"(^|[^a-z])(gj|wp|nice(?! try)|well played|bien jou[eé]|bj)([^a-z]|$)",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>What a person's chat line gets from a bot: "gg" for a "gg", "thanks" for praise, nothing for the rest.</summary>
    internal static string? AnswerTo(string text) => GoodGame.IsMatch(text) ? "gg" : Praise.IsMatch(text) ? "thanks" : null;

    /// <summary>The line of a kill of a person, by how much health the killer has left.</summary>
    internal static string TauntOf(double healthLeft) => healthLeft is > 0.0 and < 0.3 ? "taunt-close" : "taunt";
    // Owner, 17 December 2026: "an option to cancel a gank, tell him to go back to the jungle".
    private static readonly System.Text.RegularExpressions.Regex CancelAsk = new(
        @"(no gank|stop gank|cancel|annule|back to (the )?jungle|go jungle|retourne (en |a la |à la )?jungle|va jungle|farm (ta |your )?jungle)",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    private static readonly System.Text.RegularExpressions.Regex GankAsk = new(
        @"(^|[^a-z])gank([^a-z]|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>
    /// A person's chat line (ProductionChatService): a team line asking for a gank goes to its team's jungler; a "gj", "gg" or "wp" gets one
    /// bot's thanks (a teammate's in team chat; in /all one bot of each team, "gg" for a "gg").
    /// </summary>
    public void Hear(SessionParticipant from, bool team, string text)
    {
        if (from.IsBot && !People.Contains(from) || string.IsNullOrWhiteSpace(text)) return;
        var now = _combat.CurrentTime;
        var lower = text.ToLowerInvariant();
        if (team && CancelAsk.IsMatch(lower))
        {
            foreach (var seat in _seats.Values)
                if (seat.Jungler && seat.Participant.Team == from.Team && seat.Brain is UtilityBrain jungler) jungler.CancelGank(now);
            return;
        }
        if (team && GankAsk.IsMatch(lower))
        {
            var (lane, label) = lower.Contains("top") ? (0, "top") : lower.Contains("mid") ? (1, "mid")
                : lower.Contains("bot") || lower.Contains("bas") ? (2, "bot") : (-1, "");
            var mind = MindedOf(from.Team);
            var junglers = _seats.Values.Where(seat => seat.Jungler && seat.Participant.Team == from.Team && seat.Brain is UtilityBrain).ToList();
            // No jungler among the bots, or the lanes are over: whoever can come comes, as for any other call for help.
            if (mind is not null && (junglers.Count == 0 || !mind.Laning))
            {
                if (from.Hero is { } caller) mind.Hear(new Ask(AskKind.Come, caller.NetId, lane, caller.Position));
                return;
            }
            foreach (var seat in junglers)
                if (from.Hero is { } hero)
                    ((UtilityBrain)seat.Brain).RequestGank(lane, hero.NetId, lane < 0 ? (label.Length > 0 ? label : from.Name) : label, now);
            return;
        }
        if (team && AskReader.Read(text) is { } read)
        {
            if (MindedOf(from.Team) is { } mind)
            {
                if (from.Hero is { } hero) mind.Hear(new Ask(read.Kind, hero.NetId, read.Lane, hero.Position));
            }
            else if (Order(read) is { } order)
                foreach (var seat in _seats.Values)
                    if (seat.Participant.Team == from.Team && seat.Brain is UtilityBrain brain) brain.HearOrder(order.Kind, order.Lane, now);
            return;
        }
        if (AnswerTo(lower) is not { } answer) return;
        if (answer == "gg" && _combat.GameOver) answer = "gg-end";
        var teams = team ? new[] { from.Team } : new[] { Team.Order, Team.Chaos };
        foreach (var side in teams)
        {
            var candidates = _seats.Values.Where(seat => seat.Participant.Team == side && seat.Brain is UtilityBrain).ToList();
            if (candidates.Count == 0) continue;
            var turned = candidates[(_turn++ & 0x7fffffff) % candidates.Count];
            // Praise is for the one who has just killed, when one has: another's "ty" is for nothing.
            var seat = answer == "thanks" && candidates.Where(c => _killedAt.TryGetValue(c, out var at) && now - at < 20.0).MaxBy(c => _killedAt[c]) is { } praised
                ? praised : turned;
            if (((UtilityBrain)seat.Brain).Line(answer, _turn) is { } line)
                _replies.Add((seat, line, !team, now + 1.2 + (_turn % 4) * 0.6));
        }
    }

    /// <summary>An ask as an order for bots that play without a team's mind: Dragon, Baron, or a lane to push or hold.</summary>
    private static (string Kind, int Lane)? Order((AskKind Kind, int Lane) ask) => ask.Kind switch
    {
        AskKind.Dragon => ("drag", -1),
        AskKind.Baron => ("baron", -1),
        AskKind.Defend when ask.Lane >= 0 => ("def", ask.Lane),
        AskKind.Push when ask.Lane >= 0 => ("group", ask.Lane),
        _ => null,
    };

    /// <summary>The mind of a team whose bots play with it; null for the others.</summary>
    private TeamMind? MindedOf(Team team) =>
        _seats.Values.Any(seat => seat.Participant.Team == team && !IsPerson(seat) && seat.Brain is UtilityBrain { Tuning.TeamMind: true }) ? MindOf(team) : null;

    private bool IsPerson(Seat seat) => People.Contains(seat.Participant);

    /// <summary>
    /// A person's map ping (DuelSession.MapPinged), with what it points at and whether it is the fall back one: until 22 December
    /// 2026 only its place came through, and the two nearest bots ran to where they were told to leave.
    /// </summary>
    public void Pinged(SessionParticipant from, Position2 at, uint target, bool danger)
    {
        if (from.IsBot && !People.Contains(from) || from.Hero is not { } hero) return;
        var struck = target == 0 ? null : _world.Get(target);
        if (MindedOf(from.Team) is { } mind)
        {
            var kind = danger ? AskKind.Careful : struck is { Kind: EntityKind.Hero } && struck.Team != from.Team ? AskKind.Focus : AskKind.Come;
            mind.Hear(new Ask(kind, hero.NetId, -1, struck is null ? at : struck.Position, target, Ping: true));
            return;
        }
        if (danger) return;
        foreach (var seat in _seats.Values)
            if (seat.Participant.Team == from.Team && seat.Brain is UtilityBrain brain) brain.HearPing(at, _combat.CurrentTime);
    }

    /// <summary>
    /// What a team's bots say to it, through its one voice (<see cref="TeamVoice"/>): their answers to a person, their team's plan, and what this
    /// bot has to tell if it is worth it. A team without a person has nobody to tell.
    /// </summary>
    private void Speak(Seat seat, UtilityBrain talker, Entity hero, double now)
    {
        var team = seat.Participant.Team;
        if (IsPerson(seat)) return;
        var people = People.Where(person => person.Team == team && person.Hero is not null).Select(person => person.Hero!).ToList();
        if (people.Count == 0) return;
        if (!_voices.TryGetValue(team, out var voice)) _voices[team] = voice = new TeamVoice();
        var fighting = people.Any(person => person.Alive && _foughtAt.TryGetValue(person.NetId, out var at) && now - at < 4.0);
        var french = talker.Tuning.Chat.Trim().ToLowerInvariant() switch { "fr" => true, "en" => false, _ => (bool?)null };
        if (french is null) return;
        void Out(ulong speaker, string line)
        {
            if (!_seats.TryGetValue(speaker, out var by) || by.Participant.Hero is not { } body) return;
            by.Stats.Note(now, "say: " + line, body);
            Say?.Invoke(by.Participant, line, false);
        }
        if (talker.Tuning.TeamMind && _minds.TryGetValue(team, out var mind))
        {
            ulong SeatOf(uint id) => _seats.FirstOrDefault(x => x.Value.Participant.Hero?.NetId == id).Key;
            foreach (var answer in mind.TakeAnswers())
            {
                var line = french.Value ? answer.French : answer.English;
                if (voice.Lets(TeamVoice.Rank.Answer, answer.Key, line, 0, now, fighting)) Out(SeatOf(answer.Speaker), line);
            }
            if (mind.Plan(now) is { } plan && (french.Value ? plan.French : plan.English) is var told &&
                voice.Lets(TeamVoice.Rank.Plan, "plan-" + plan.Key, told, 0, now, fighting)) Out(SeatOf(plan.Speaker), told);
        }
        var near = people.Any(person => person.Alive && MinimalBrain.Distance(person.Position, hero.Position) < 2500.0);
        var me = seat.Participant.PlayerId;
        for (var index = 0; index < talker.Said.Count; index++)
            if (voice.Lets(TeamVoice.RankOf(talker.SaidKeys[index], talker.Tuning.TeamMind, near), talker.SaidKeys[index], talker.Said[index], me, now, fighting))
                Out(me, talker.Said[index]);
        if (voice.Waiting(now, fighting) is { } kept) Out(kept.Speaker, kept.Text);
    }

    private void FlushReplies(double now, bool all)
    {
        for (var i = _replies.Count - 1; i >= 0; i--)
        {
            var (seat, text, toAll, due) = _replies[i];
            if (!all && now < due) continue;
            _replies.RemoveAt(i);
            if (seat.Participant.Hero is { } hero) seat.Stats.Note(now, (toAll ? "all: " : "say: ") + text, hero);
            Say?.Invoke(seat.Participant, text, toAll);
        }
    }

    /// <summary>After the step's decisions: a seat whose kills went up as a person of the other team died taunts in /all (once a minute).</summary>
    private void WatchKills(double now)
    {
        var died = new List<Team>();
        foreach (var person in People)
        {
            if (person.Hero is not { } hero) continue;
            var alive = hero.Alive;
            if (_peopleAlive.TryGetValue(person.PlayerId, out var was) && was && !alive) died.Add(person.Team);
            _peopleAlive[person.PlayerId] = alive;
        }
        foreach (var seat in _seats.Values)
        {
            if (seat.Participant.Hero is not { } hero) continue;
            var kills = hero.ChampionKills;
            var before = _kills.TryGetValue(seat, out var k) ? k : kills;
            _kills[seat] = kills;
            if (kills > before) _killedAt[seat] = now;
            if (kills <= before || !died.Contains(seat.Participant.Team == Team.Order ? Team.Chaos : Team.Order)) continue;
            if (_tauntedAt.TryGetValue(seat, out var at) && now - at < 60.0) continue;
            if (seat.Brain is UtilityBrain brain && brain.Line(TauntOf(hero.MaxHealth > 0.0 ? hero.Health / hero.MaxHealth : 0.0), ++_turn) is { } line)
            {
                _tauntedAt[seat] = now;
                _replies.Add((seat, line, true, now + 1.0 + (_turn % 3) * 0.5));
            }
        }
    }

    /// <summary>The shop's prices and recipes for a hero (its inventory counted); none: the brains buy only potions.</summary>
    public Func<Entity, IBrainShop>? ShopFor { get; init; }

    /// <summary>Whether the shop takes a purchase from the hero now (<c>ShopService.CanShop</c>); none: never.</summary>
    public Func<Entity, bool>? CanShop { get; init; }

    /// <summary>The seats people play (their allies' <see cref="UnitView.Player"/>); none: every ally reads as a bot.</summary>
    public IReadOnlyList<SessionParticipant> People { get; init; } = Array.Empty<SessionParticipant>();

    /// <summary>The map's brush patches by inner cell (<see cref="BrushPatches"/>), shared by every seat.</summary>
    public IReadOnlyList<IReadOnlyList<Position2>> Brush { get; init; } = [];
    /// <summary>Amber Classic: whether a champion can walk to a point of the map (the navigation grid, 65 off the walls); null = unknown.</summary>
    public Func<Position2, bool>? Walkable { get; init; }

    /// <summary>
    /// Sundial's brush view (server.bot.utility.brush-spots): each brush of the navigation grid as the centres of its inner cells, the
    /// grass cells whose four neighbours are cells of the same brush, where a hero's whole circle stands on its grass.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<Position2>> BrushPatches(Data.NavigationGrid grid)
    {
        var labels = grid.BrushLabels;
        var patches = new SortedDictionary<int, List<Position2>>();
        for (var row = 1; row < grid.CountY - 1; row++)
            for (var column = 1; column < grid.CountX - 1; column++)
            {
                var label = labels[row * grid.CountX + column];
                if (label == 0 || labels[row * grid.CountX + column - 1] != label || labels[row * grid.CountX + column + 1] != label ||
                    labels[(row - 1) * grid.CountX + column] != label || labels[(row + 1) * grid.CountX + column] != label)
                    continue;
                if (!patches.TryGetValue(label, out var cells)) patches[label] = cells = new List<Position2>();
                cells.Add(grid.CellToWorld(new Data.NavCell(column, row)));
            }
        return patches.Values.Select(cells => (IReadOnlyList<Position2>)cells).ToList();
    }

    /// <summary>The match's map id (<see cref="Observation.Map"/>).</summary>
    public int Map { get; init; } = GameMaps.Normal;

    private static bool RiftMap(int map) => GameMaps.IsRift(map);

    /// <summary>Amber Classic: the new Twisted Treeline's altars (map 10's <see cref="Maps.TwistedTreelineScript"/>); none: no altars in the
    /// observation.</summary>
    public Maps.TwistedTreelineScript? Treeline { get; init; }

    /// <summary>The match's jungle (camps and their monsters); none: no camps in the observation.</summary>
    public Amberline.Simulation.Neutral.JungleScheduler? Jungle { get; init; }

    /// <summary>The ground height at a point, for a cast request's positions.</summary>
    public Func<Position2, double> Height { get; init; } = _ => 0.0;

    /// <param name="sees">Whether the seat's team sees a unit (its client's view).</param>
    public BrainSeats(WorldState world, CombatService combat, SpellSystem spells, WaveScheduler? waves,
        BotController? bots, Func<SessionParticipant, Entity, bool> sees)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _combat = combat ?? throw new ArgumentNullException(nameof(combat));
        _spells = spells ?? throw new ArgumentNullException(nameof(spells));
        _waves = waves;
        _bots = bots;
        _sees = sees ?? throw new ArgumentNullException(nameof(sees));
        _combat.DamageDealt += OnDamageDealt;
    }

    private readonly Dictionary<uint, HitLearner> _hits = new();

    /// <summary>What past games learned about the bots' attacks (bots-memory.json); none to keep nothing.</summary>
    public BotMemory? Memory { get; init; }

    /// <summary>This game's learning into the memory, merged into its file (every report: each minute away from the match's thread, and at the end,
    /// where it is written before the match goes on).</summary>
    private void SaveMemory(bool final)
    {
        if (Memory is null) return;
        foreach (var learner in _hits.Values)
            if (learner.Samples >= 3) Memory.Learn(learner.Key, learner.Factor, learner.Samples);
        if (final) Memory.Save();
        else Memory.SaveInBackground();
    }

    /// <summary>
    /// After a decision: the square it stands in (seconds), and its death there when it was avoidable (no ally within 1200, or fewer allies
    /// than enemies: a death in an even fight says nothing about the place); the aimed throws it just cast (BrainSeats watches them hit).
    /// </summary>
    private void Learn(Seat seat, Entity hero, Observation o, double period, double now)
    {
        if (Memory is null) return;
        var team = hero.Team.ToString();
        if (hero.Alive)
        {
            seat.LastPlace = hero.Position;
            var allies = o.Allies.Count(a => !a.Dead && MinimalBrain.Distance(a.Position, hero.Position) < 1200.0);
            var enemies = o.Enemies.Count(e => !e.Dead && MinimalBrain.Distance(e.Position, hero.Position) < 1200.0);
            seat.Avoidable = allies == 0 || allies + 1 < enemies;
            Memory.Stood(BotMemory.CellKey(Map, team, hero.Position.X, hero.Position.Z), period, 0);
        }
        else if (seat.WasAlive && seat.Avoidable)
            Memory.Stood(BotMemory.CellKey(Map, team, seat.LastPlace.X, seat.LastPlace.Z), 0.0, 1);
        seat.WasAlive = hero.Alive;
        if (seat.Brain is UtilityBrain thrower)
            foreach (var act in _acts)
                if (act.Kind == BrainActionKind.Cast && thrower.TakeAim(act.Slot) is { } aimed)
                    _throws.Add(new Throw(hero.NetId, aimed.Target, aimed.Key, aimed.Deadline));
        for (var i = _throws.Count - 1; i >= 0; i--)
            if (now > _throws[i].Deadline)
            {
                Memory.Thrown(_throws[i].Key, hit: false);
                _throws.RemoveAt(i);
            }
    }

    private sealed record Throw(uint Hero, uint Target, string Key, double Deadline);
    private readonly List<Throw> _throws = new();

    /// <summary>An enemy hero's 3 s of hits on a bot hero, against the threat estimate for it at the first hit.</summary>
    private sealed class Window(double start, double predicted, string key)
    {
        public double Start { get; } = start;
        public double Predicted { get; } = predicted;
        public string Key { get; } = key;
        public double Dealt { get; set; }
    }
    private readonly Dictionary<(uint Source, uint Target), Window> _windows = new();

    private void WatchHit(Entity source, Entity target, double amount, DamageSourceKind kind, double time)
    {
        if (Memory is null) return;
        // Its aimed throw landed: a spell's damage on the hero it aimed at, before the throw's deadline.
        if (kind is DamageSourceKind.Spell or DamageSourceKind.SpellAoe)
            for (var i = 0; i < _throws.Count; i++)
                if (_throws[i].Hero == source.NetId && _throws[i].Target == target.NetId && time <= _throws[i].Deadline)
                {
                    Memory.Thrown(_throws[i].Key, hit: true);
                    _throws.RemoveAt(i);
                    break;
                }
        // An enemy hero hitting one of the brain's heroes: its 3 s window against the estimate.
        if (source.Kind != EntityKind.Hero || target.Kind != EntityKind.Hero || source.Team == target.Team) return;
        if (!_seats.Values.Any(seat => seat.Participant.Hero == target)) return;
        foreach (var ((src, dst), open) in _windows.ToList())
            if (time - open.Start > 3.0)
            {
                Memory.Threatened(open.Key, open.Dealt / Math.Max(1.0, open.Predicted));
                _windows.Remove((src, dst));
            }
        if (!_windows.TryGetValue((source.NetId, target.NetId), out var window))
        {
            var @class = BrainBuilds.ClassOf(source.ChampionName).ToString();
            var human = People.Any(person => ReferenceEquals(person.Hero, source));
            window = new Window(time, UtilityBrain.HeroThreat(source.AttackDamage, source.Level, source.AbilityPower, human, target.Armor,
                target.SpellBlock), BotMemory.ThreatKey(@class, source.Level, human));
            _windows[(source.NetId, target.NetId)] = window;
        }
        window.Dealt += amount;
    }

    private IReadOnlyDictionary<string, string>? LearnedOf(Seat seat)
    {
        if (Memory is null) return null;
        var learned = new Dictionary<string, string>(StringComparer.Ordinal);
        if (seat.Participant.Hero is { } hero)
        {
            learned["AttackFactor"] = _hits.TryGetValue(hero.NetId, out var hits) && hits.Samples >= 3
                ? $"{hits.Factor:0.00} (this game, {hits.Samples} attacks)"
                : Memory.Get(BotMemory.Key(hero.ChampionName, hero.Inventory.Select(item => item?.ItemId ?? 0))) is { } kept
                    ? $"{kept.Factor:0.00} (memory, {kept.Samples} attacks)" : "1.00 (nothing learned)";
            learned["DeathMapHere"] = $"{Memory.Danger(Map, hero.Team.ToString(), hero.Position.X, hero.Position.Z):0.00}";
        }
        if (seat.Brain is UtilityBrain brain)
        {
            learned["Engagements"] = $"{brain.JudgedGood} good, {brain.JudgedBad} bad this game";
            learned["LastEngageFactor"] = $"{brain.LastEngageFactor:0.00}";
        }
        return learned;
    }

    /// <summary>When a hero last struck another or was struck by one.</summary>
    private readonly Dictionary<uint, double> _foughtAt = new();

    /// <summary>A bot hero's attack (and the procs at the same instant) on an enemy hero, against what its stats predict.</summary>
    private void OnDamageDealt(Entity source, Entity target, double amount, DamageSourceKind kind, double time)
    {
        WatchHit(source, target, amount, kind, time);
        if (source.Kind != EntityKind.Hero || target.Kind != EntityKind.Hero || source.Team == target.Team) return;
        _foughtAt[source.NetId] = _foughtAt[target.NetId] = time;
        if (kind is not (DamageSourceKind.Basic or DamageSourceKind.Proc)) return;
        var key = BotMemory.Key(source.ChampionName, source.Inventory.Select(item => item?.ItemId ?? 0));
        if (!_hits.TryGetValue(source.NetId, out var learner) || learner.Key != key) _hits[source.NetId] = learner = new HitLearner { Key = key };
        var expected = kind == DamageSourceKind.Basic
            ? source.AttackDamage * (1.0 + Math.Clamp(source.CritChance, 0.0, 1.0) * Math.Max(0.0, source.CritMultiplier - 1.0)) *
              100.0 / (100.0 + Math.Max(0.0, target.Armor))
            : 0.0;
        learner.Add(target.NetId, amount, expected, time);
    }

    /// <summary>
    /// What a hero's attacks really deal: hits grouped by instant and target (the attack and its procs: Sheen, Lich Bane, Wit's End,
    /// Malady, Madred's...), each instant's total against the attack's prediction, averaged (0.3 of each new instant, kept 0.3-4).
    /// </summary>
    internal sealed class HitLearner
    {
        /// <summary>The champion and items it learns for (BotMemory.Key): a new item starts a new learner.</summary>
        public string Key { get; init; } = "";
        private double _time = -1.0, _sum, _expected;
        private uint _target;
        public double Factor { get; private set; } = 1.0;
        public int Samples { get; private set; }

        public void Add(uint target, double amount, double expected, double time)
        {
            if (target != _target || Math.Abs(time - _time) > 0.05) Close();
            if (_time < 0.0) { _time = time; _target = target; }
            _sum += amount;
            _expected += expected;
        }

        public double FactorAt(double now)
        {
            if (_time >= 0.0 && now - _time > 0.1) Close();
            return Samples >= 3 ? Factor : 1.0;
        }

        private void Close()
        {
            if (_time >= 0.0 && _expected > 1.0)
            {
                var ratio = Math.Clamp(_sum / _expected, 0.3, 4.0);
                Factor = Samples == 0 ? ratio : 0.7 * Factor + 0.3 * ratio;
                Samples++;
            }
            _time = -1.0;
            _sum = _expected = 0.0;
            _target = 0;
        }
    }

    /// <summary>Puts a brain on a seat and releases the seat from the bot scripts.</summary>
    public void Attach(SessionParticipant participant, IBrain brain, int laneId, bool jungler = false)
    {
        ArgumentNullException.ThrowIfNull(participant);
        ArgumentNullException.ThrowIfNull(brain);
        var stagger = _seats.Count % 3 * (DecisionSeconds / 3.0);
        var teamIndex = _seats.Values.Count(other => other.Participant.Team == participant.Team);
        _seats[participant.PlayerId] = new Seat(participant, brain, laneId) { NextDecision = stagger, TeamIndex = teamIndex, Jungler = jungler };
        _bots?.SetSeatScripted(participant.PlayerId, true);
    }

    /// <summary>Gives every seat back to the bot scripts and stops deciding (the server's fallback when a brain fails).</summary>
    public void Release()
    {
        foreach (var playerId in _seats.Keys) _bots?.SetSeatScripted(playerId, false);
        _seats.Clear();
    }

    /// <summary>
    /// The lane of each of a team's brain seats (Sundial's RiftPolicy route without its jungler): each by its role lane while that
    /// lane has room, else the lane with the most room left. On a three-lane map mid takes one, bottom two and top the rest; on
    /// another map every seat keeps its role lane.
    /// </summary>
    public static int[] AssignLanes(IReadOnlyList<string> champions) =>
        AssignLanes(champions.Select(BotController.RoleLaneIndex).ToList(), MapDefinitions.Lanes.Count == 3);

    /// <summary>
    /// The bots' lanes on a team with people (Sundial server.bot.utility.sr-coverage, at the start): the people take their champions' role
    /// lanes first, then the bots share out the room left by the rule below.
    /// </summary>
    /// <summary>Amber Classic: a person (or seat) with Smite in either summoner slot.</summary>
    public static bool HasSmite(SessionParticipant seat) =>
        seat.SummonerSpell1.Contains("Smite", StringComparison.OrdinalIgnoreCase) || seat.SummonerSpell2.Contains("Smite", StringComparison.OrdinalIgnoreCase);

    // The lane each person's champion is read on at the start (ComposeLanes), until the brain has seen where the person stands.
    private readonly Dictionary<ulong, int> _peopleLanes = new();

    /// <summary>
    /// NOT SUNDIAL (Amber Classic, owner, 22 December 2026: "a viable composition"): the laners' lanes on a three-lane map, by the places the
    /// whole team's champions fit best (<see cref="TeamComposition.Assign"/>), the rule the platform draws the bots' champions with: Lux goes
    /// mid when the team has a support, Corki bottom. The people's places count, a person with Smite jungles. A team over five keeps
    /// <see cref="AssignLanes(IReadOnlyList{string}, IReadOnlyList{string})"/>.
    /// </summary>
    public int[] ComposeLanes(IReadOnlyList<SessionParticipant> people, IReadOnlyList<SessionParticipant> laners, SessionParticipant? jungler)
    {
        var count = people.Count + laners.Count + (jungler is null ? 0 : 1);
        if (count is 0 or > TeamComposition.FullTeam)
            return AssignLanes(people.Where(seat => !HasSmite(seat)).Select(seat => seat.ChampionName).ToList(), laners.Select(seat => seat.ChampionName).ToList());
        var seats = people.Select(seat => new TeamSeat(seat.ChampionName, Person: true, HasSmite(seat)))
            .Concat(laners.Select(seat => new TeamSeat(seat.ChampionName, Person: false)));
        if (jungler is not null) seats = seats.Append(new TeamSeat(jungler.ChampionName, Person: false, Smite: true));
        var lanes = TeamComposition.Assign(seats.ToArray()).Select(TeamComposition.LaneOf).ToArray();
        for (var i = 0; i < people.Count; i++)
            if (!HasSmite(people[i])) _peopleLanes[people[i].PlayerId] = lanes[i];
        return lanes[people.Count..(people.Count + laners.Count)];
    }

    public static int[] AssignLanes(IReadOnlyList<string> people, IReadOnlyList<string> bots) =>
        AssignLanes(people.Concat(bots).Select(BotController.RoleLaneIndex).ToList(), MapDefinitions.Lanes.Count == 3)[people.Count..];

    /// <summary>The rule above on the seats' role lanes (0 L, 1 C, 2 R, -1 none): testable without the map's data.</summary>
    internal static int[] AssignLanes(IReadOnlyList<int> people, IReadOnlyList<int> bots, bool threeLanes) =>
        AssignLanes(people.Concat(bots).ToList(), threeLanes)[people.Count..];

    internal static int[] AssignLanes(IReadOnlyList<int> wanted, bool threeLanes)
    {
        var lanes = wanted.ToArray();
        if (!threeLanes) return lanes;
        var room = new[] { Math.Max(1, wanted.Count - 3), 1, 2 };
        var placed = new bool[wanted.Count];
        // First every seat whose role lane still has room, in roster order; then the others where most room is left.
        for (var i = 0; i < wanted.Count; i++)
        {
            if (wanted[i] is < 0 or > 2 || room[wanted[i]] <= 0) continue;
            room[wanted[i]]--;
            placed[i] = true;
        }
        for (var i = 0; i < wanted.Count; i++)
        {
            if (placed[i]) continue;
            var best = 0;
            for (var lane = 1; lane < 3; lane++)
                if (room[lane] > room[best]) best = lane;
            lanes[i] = best;
            room[best]--;
        }
        return lanes;
    }

    public bool Drives(ulong playerId) => _seats.ContainsKey(playerId);

    public BrainSeatStats? StatsOf(ulong playerId) => _seats.TryGetValue(playerId, out var seat) ? seat.Stats : null;

    /// <summary>NOT SUNDIAL (Amber Classic): called with the report every <see cref="ReportSeconds"/> of game time and once at the game's end.</summary>
    public Action<BrainReport>? Reporting { get; set; }
    public double ReportSeconds { get; init; } = 60.0;
    /// <summary>Where the brains' profiles came from (BotTuning.Set.Source), for the report.</summary>
    public string TuningSource { get; init; } = "built-in";
    private double _nextReport;
    private bool _finalReport;

    /// <summary>NOT SUNDIAL (Amber Classic): every brain seat's diagnostics now, for the operator's game-by-game review.</summary>
    public BrainReport Report(bool final) => new(Map, Math.Round(_combat.CurrentTime, 1), final, TuningSource,
        _seats.Values.Select(seat => seat.Stats.Row(seat.Participant, seat.LaneId, seat.Jungler,
            seat.Brain is UtilityBrain u ? u.Tuning.Name : seat.Brain.GetType().Name) with { Learned = LearnedOf(seat), Style = (seat.Brain as UtilityBrain)?.Style?.Name }).ToList(),
        People.Where(person => person.Hero is not null).Select(person => new BrainPersonRow(person.Name, person.ChampionName, person.Team.ToString(),
            person.Hero!.LaneMinionsKilled, person.Hero.NeutralMinionsKilled)).ToList())
        {
            Positions = _positions.ToList(), Camps = CampRows(), Fair = Referee ? _fair.Rows() : null, Trace = Referee && final ? _trace.Taken(ItemGold) : null,
            Choices = Referee && final ? new TeamChoiceRows(TeamMind.OptionColumns, _minds.Values.SelectMany(mind => mind.ChoicesSoFar(_combat.CurrentTime)).OrderBy(choice => choice.Time).ToList()) : null,
            Plans = _minds.Values.SelectMany(mind => mind.PlansSoFar(_combat.CurrentTime)).OrderBy(plan => plan.From).ToList(),
        };

    // 1.0.0.150 (owner, 21 December 2026: "the Twisted Treeline junglers struggle, the ARAM bots don't take the heals"): how long each camp
    // (the health relics are camps too) stood waiting and how often it was taken, sampled with the positions.
    private readonly Dictionary<int, (bool Up, int Spawned, int Taken, double UpSeconds)> _campTrack = new();

    private void TrackCamps()
    {
        if (Jungle is null) return;
        foreach (var camp in Jungle.Camps.Values)
        {
            var up = Jungle.MembersForCamp(camp.Definition.Number).Any(member => member.Entity.Alive);
            _campTrack.TryGetValue(camp.Definition.Number, out var track);
            if (up && !track.Up) track.Spawned++;
            if (!up && track.Up) track.Taken++;
            if (up) track.UpSeconds += PositionSeconds;
            track.Up = up;
            _campTrack[camp.Definition.Number] = track;
        }
    }

    private List<BrainCampRow> CampRows() => Jungle is null ? [] : Jungle.Camps.Values
        .Where(camp => camp.Definition.SpawnPoints.Count > 0 && _campTrack.ContainsKey(camp.Definition.Number))
        .Select(camp => (camp.Definition, Track: _campTrack[camp.Definition.Number]))
        .Select(row => new BrainCampRow(row.Definition.Number, string.Join(",", row.Definition.Roster),
            Math.Round(row.Definition.GroupPosition.X), Math.Round(row.Definition.GroupPosition.Z), row.Definition.RespawnDelay,
            row.Track.Spawned, row.Track.Taken, row.Track.UpSeconds)).ToList();

    // Amber Classic (owner, 18 December 2026: "add a way to see the allies' and enemies' positions in your reports"): every hero of both
    // teams, bots and persons, every 2 s of game time, the last 30 minutes. One line per hero: "Champion|Team|x|z|health %", "dead" in
    // place of the health while dead.
    private readonly List<BrainPositions> _positions = new();
    private double _nextPositions;
    private const double PositionSeconds = 2.0;

    private void TrackPositions(double now)
    {
        if (now < _nextPositions) return;
        _nextPositions = now + PositionSeconds;
        TrackCamps();
        var heroes = new List<string>();
        foreach (var unit in _world.Entities.Values)
        {
            if (unit.Kind != EntityKind.Hero) continue;
            var health = unit.Alive ? Math.Round(100.0 * unit.Health / Math.Max(1.0, unit.MaxHealth)).ToString(System.Globalization.CultureInfo.InvariantCulture) : "dead";
            heroes.Add($"{unit.ChampionName}|{unit.Team}|{Math.Round(unit.Position.X)}|{Math.Round(unit.Position.Z)}|{health}");
        }
        _positions.Add(new BrainPositions(Math.Round(now, 1), heroes) { Points = Map == GameMaps.CrystalScar ? PointsLine() : null });
        if (_positions.Count > 900) _positions.RemoveAt(0);
    }

    private string PointsLine()
    {
        var owners = string.Concat(_world.Entities.Values.Where(unit => unit.Alive && unit.ChampionName == "OdinNeutralGuardian").OrderBy(unit => unit.NetId)
            .Select(unit => unit.Team switch { Team.Order => 'O', Team.Chaos => 'C', _ => 'n' }));
        return $"{owners} {_combat.DominionNexusHealth(Team.Order):0}/{_combat.DominionNexusHealth(Team.Chaos):0}";
    }

    private void MaybeReport()
    {
        if (_seats.Count == 0) return;
        if (_combat.GameOver)
        {
            if (_finalReport) return;
            _finalReport = true;
            SaveMemory(final: true);
            Reporting?.Invoke(Report(final: true));
            return;
        }
        if (_combat.CurrentTime < _nextReport) return;
        _nextReport = _combat.CurrentTime + ReportSeconds;
        SaveMemory(final: false);
        Reporting?.Invoke(Report(final: false));
    }

    /// <summary>
    /// NOT RETAIL (server time, 21 December 2026): what a team sees, asked of one unchanged world: the same answers as <c>_sees</c>, with the team's
    /// sight read once instead of once for each unit a bot looks at (half of a ten-champion match's simulation time). Null asks <c>_sees</c>.
    /// </summary>
    public Func<Team, Func<Entity, bool>>? SightNow { get; init; }

    // The sight of each team and its answers so far, dropped at each Tick and after every order a bot gives (the world may have changed).
    private readonly Dictionary<Team, (Func<Entity, bool> Sees, Dictionary<uint, bool> Answers)> _sightNow = new();

    // When each camp comes back, as each team knows it: the same for its bots of one step, kept and dropped with the sight.
    private readonly Dictionary<(Team Team, int Camp), double> _campBackNow = new();

    private void ForgetSight()
    {
        _sightNow.Clear();
        _campBackNow.Clear();
    }

    /// <summary>1.0.0.150 (owner, 23 December 2026: "no cheating on sight"): whether a team sees a point, for the shots in flight; null: every shot is known.</summary>
    public Func<Team, Position2, bool>? SeesPoint { get; init; }

    /// <summary>An enemy shot at <paramref name="at"/> as this bot may know it: from the fog it is not shown (<see cref="BotTuning.FairEyes"/>), or shown and counted.</summary>
    private bool Shows(Observation o, Team team, Position2 at, bool fair)
    {
        if (SeesPoint is null || (!fair && !Referee) || SeesPoint(team, at)) return true;
        if (!fair) o.ShotsUnseen++;
        return !fair;
    }

    private bool Sees(SessionParticipant seat, Entity unit)
    {
        if (SightNow is null) return _sees(seat, unit);
        if (!_sightNow.TryGetValue(seat.Team, out var sight)) _sightNow[seat.Team] = sight = (SightNow(seat.Team), new Dictionary<uint, bool>());
        if (!sight.Answers.TryGetValue(unit.NetId, out var seen)) sight.Answers[unit.NetId] = seen = sight.Sees(unit);
        return seen;
    }

    /// <summary>One step after the simulation's: the brains due now decide on the same state, then their acts go out in seat order.</summary>
    public void Tick()
    {
        MaybeReport();
        if (_combat.GameOver) { FlushReplies(_combat.CurrentTime, all: true); return; }
        var now = _combat.CurrentTime;
        WatchKills(now);
        TrackPositions(now);
        FlushReplies(now, all: false);
        ForgetSight();
        if (Referee)
        {
            if (!_hearsDeaths) { _hearsDeaths = true; _combat.UnitDied += (unit, killer) => _trace.Died(_combat.CurrentTime, unit, killer); }
            _fair.Look(now, _world, _seats.Values.Select(seat => seat.Participant), Sees);
            _trace.Look(now, _world, (team, unit) => _seats.Values.FirstOrDefault(seat => seat.Participant.Team == team) is { } viewer && Sees(viewer.Participant, unit),
                hero => _minds.TryGetValue(hero.Team, out var mind) ? mind.OrdersOf(hero.NetId) : default, () => (BossBack(true, now), BossBack(false, now)));
        }
        foreach (var seat in _seats.Values)
        {
            if (now + 1e-9 < seat.NextDecision || seat.Participant.Hero is not { } hero) continue;
            var period = seat.Brain is UtilityBrain tuned ? DecisionSeconds * Math.Clamp(tuned.Tuning.ThinkEvery, 0.5, 10.0) : DecisionSeconds;
            seat.NextDecision = Math.Max(seat.NextDecision + period, now);
            seat.Stats.Sample(hero, now);
            var observation = Observe(seat, hero, now);
            seat.Kit = observation.Self.Spells;
            if (BotTrace.On) { TraceChannel(seat, observation.Self, now); TraceRage(seat, observation, now); }
            _acts.Clear();
            seat.Brain.Decide(observation, _acts);
            if (Referee) _fair.Decided(now, seat.Participant, hero, observation, _acts, Sees);
            seat.Stats.Decisions++;
            seat.Stats.Count(seat.Brain.Task, period);
            seat.Stats.Trace(now, seat.Brain.Task, hero);
            seat.Stats.Watch(observation, seat.Brain.Task, hero.Alive);
            seat.Stats.WatchFarm(observation, hero, seat.Brain.Task);
            Learn(seat, hero, observation, period, now);
            if (seat.Brain is UtilityBrain shooter) seat.Stats.Shots = new BrainShots(shooter.ShotsThreatening, shooter.DodgesSent, shooter.ShotsTaken);
            foreach (var spell in observation.Self.Spells)
                if (spell.Rank > 0 && spell.Effect != default) seat.Stats.Effects.Add(spell.Name);
            if (seat.Brain is UtilityBrain teller)
                foreach (var ev in teller.Events)
                    foreach (var mate in _seats.Values)
                        if (!ReferenceEquals(mate, seat) && mate.Participant.Team == seat.Participant.Team && mate.Brain is UtilityBrain listener)
                            listener.Hear(ev, hero.NetId, now);
            if (seat.Brain is UtilityBrain scout)
                foreach (var (camp, until) in scout.Marks)
                    foreach (var mate in _seats.Values)
                        if (!ReferenceEquals(mate, seat) && mate.Participant.Team == seat.Participant.Team && mate.Brain is UtilityBrain other)
                            other.LearnSite(camp, until);
            if (seat.Brain is UtilityBrain caster)
                foreach (var note in caster.SummonerNotes) seat.Stats.Note(now, note.StartsWith("why ", StringComparison.Ordinal) ? note : "summoner: " + note, hero);
            if (seat.Brain is UtilityBrain talker) Speak(seat, talker, hero, now);
            seat.Results.Clear();
            if (_acts.Count > 0) ForgetSight();
            foreach (var act in _acts)
            {
                var payload = BrainPackets.Encode(hero.NetId, act, Height);
                var accepted = payload is not null && Send(seat.Participant, payload);
                seat.Results.Add(new BrainActionResult(act, accepted));
                seat.Stats.Acts[(int)act.Kind]++;
                if (!accepted) seat.Stats.Refused[(int)act.Kind]++;
                // Amber Classic (champions bench, 18 December 2026: Shen, Sejuani and Karma had refused casts with no reason in the report):
                // a refused champion spell is checked again against the server's cast gate (CanCast) right away, and its reason counted.
                if (!accepted && act.Kind == BrainActionKind.Cast && act.Slot is >= 0 and < 4)
                {
                    string why;
                    try
                    {
                        var at = new Position3(act.Point.X, Height(act.Point), act.Point.Z);
                        var end = new Position3(act.End.X, Height(act.End), act.End.Z);
                        var check = _spells.CanCast(hero, act.Slot, act.Target, at, now, end);
                        why = check.Allowed ? "allowed by CanCast (refused at the seat's entry)" : $"{check.Failure}: {check.Reason}";
                    }
                    catch (Exception ex) { why = "check failed: " + ex.GetType().Name; }
                    var key = $"{"QWER"[act.Slot]} {(why.Length > 80 ? why[..80] : why)}";
                    seat.Stats.RefusedWhy[key] = seat.Stats.RefusedWhy.GetValueOrDefault(key) + 1;
                }
                else if (act.Kind == BrainActionKind.Cast && act.Slot is >= 0 and < 4)
                {
                    seat.Stats.Casts[act.Slot]++;
                    // Amber Classic (owner, 20 December 2026: no impossible casts): what each accepted spell was cast at, by its name.
                    if (seat.Kit is { } kit && act.Slot < kit.Length)
                    {
                        var key = $"{"QWER"[act.Slot]} {kit[act.Slot].Name} at {CastAtKind(hero, act.Target)}";
                        seat.Stats.CastAt[key] = seat.Stats.CastAt.GetValueOrDefault(key) + 1;
                        if (BotTrace.On) TraceCast(seat, observation, act, kit[act.Slot].Name, now);
                    }
                }
                else if (act.Kind == BrainActionKind.Summoner && act.Slot is 0 or 1) seat.Stats.Summoners[act.Slot]++;
            }
        }
    }

    /// <summary>1.0.0.150: a referee counts what the brains know and do against what a person could (<see cref="FairPlay"/>): the simulation's, not a live match's.</summary>
    public bool Referee { get; init; }

    /// <summary>1.0.0.150: an item's full cost, for the referee's record of the match; none: the record has no prices.</summary>
    public Func<int, double>? ItemGold { get; init; }

    private readonly FairPlay _fair = new();
    private readonly MatchTrace _trace = new();
    private bool _hearsDeaths;

    private double BossBack(bool dragon, double now)
    {
        var names = dragon ? new[] { "Dragon" } : new[] { "Worm", "Baron" };
        if (_world.Entities.Values.Any(u => u.Alive && u.Kind is EntityKind.Monster or EntityKind.Neutral && names.Any(n => u.ChampionName.StartsWith(n, StringComparison.Ordinal)))) return 0.0;
        return -1.0;
    }

    private readonly Dictionary<Seat, (double Since, string Task)> _channels = new();

    private readonly Dictionary<Seat, (double At, int Kills, int Down, double Health, bool Ended, double Gap)> _rages = new();

    /// <summary>The bench's line for an Undying Rage: how near the enemy was as it ended, whom it took, and whether he outlived it by four seconds.</summary>
    private void TraceRage(Seat seat, Observation o, double now)
    {
        var me = o.Self.Unit;
        if (me.UndyingFor > 0.0 && !_rages.ContainsKey(seat)) _rages[seat] = (now, me.Kills, o.EnemiesDead, me.HealthFraction, false, 0.0);
        if (!_rages.TryGetValue(seat, out var rage)) return;
        if (!rage.Ended && me.UndyingFor <= 0.0)
            _rages[seat] = rage = rage with { Ended = true, At = now, Down = o.EnemiesDead - rage.Down, Gap = o.Enemies.Where(e => !e.Dead).Select(e => MinimalBrain.Distance(e.Position, me.Position)).DefaultIfEmpty(9999.0).Min() };
        if (!rage.Ended || (!me.Dead && now - rage.At < 4.0)) return;
        _rages.Remove(seat);
        BotTrace.Line(FormattableString.Invariant($"{now:0.0} {me.Team} RAGE {o.Self.Champion} from-hp {rage.Health:0.00} kills {me.Kills - rage.Kills} down {rage.Down} gap {rage.Gap:0} lived {(me.Dead ? 0 : 1)} hp {me.HealthFraction:0.00}"));
    }

    /// <summary>The bench's line for a channel that has ended: how long it ran, and its caster's health.</summary>
    private void TraceChannel(Seat seat, SelfView self, double now)
    {
        if (self.Channeling) { if (!_channels.ContainsKey(seat)) _channels[seat] = (now, seat.Brain.Task); return; }
        if (!_channels.Remove(seat, out var ran)) return;
        BotTrace.Line(FormattableString.Invariant($"{now:0.0} {self.Unit.Team} CHANNEL {self.Champion} {ran.Task} ran {now - ran.Since:0.0} hp {self.Unit.HealthFraction:0.00} held {(self.Unit.Immobile ? 1 : 0)} dead {(self.Unit.Dead ? 1 : 0)}"));
    }

    /// <summary>The bench's line for an accepted cast: who, what, at what, how far, how hurt, and who stands around.</summary>
    private void TraceCast(Seat seat, Observation o, BrainAction act, string name, double now)
    {
        var me = o.Self.Unit;
        var at = act.Target != 0 && act.Target != me.Id ? o.Enemies.Concat(o.Allies).Concat(o.Minions).Concat(o.Monsters).FirstOrDefault(u => u.Id == act.Target) : null;
        var spot = at?.Position ?? act.Point;
        int Near(IEnumerable<UnitView> units, Position2 p, double reach) => units.Count(u => !u.Dead && MinimalBrain.Distance(u.Position, p) < reach);
        BotTrace.Line(FormattableString.Invariant(
            $"{now:0.0} {me.Team} CAST {o.Self.Champion} {"QWER"[act.Slot]} {name} at {at?.Champion ?? CastAtKind(_world.Entities[me.Id], act.Target).Replace(' ', '-')} hp {me.HealthFraction:0.00} his {at?.HealthFraction ?? 1.0:0.00} gap {MinimalBrain.Distance(me.Position, spot):0} from {me.Position.X:0},{me.Position.Z:0} to {spot.X:0},{spot.Z:0} open {(Walkable?.Invoke(spot) == false ? 0 : 1)} wall {Enumerable.Range(1, 19).Count(k => Walkable?.Invoke(new Position2(me.Position.X + (spot.X - me.Position.X) * k / 20.0, me.Position.Z + (spot.Z - me.Position.Z) * k / 20.0)) == false)} foes {Near(o.Enemies, me.Position, 1000)}/{Near(o.Enemies, spot, 600)} mates {Near(o.Allies, me.Position, 1000)} pets {o.Self.Pets.Count(p => o.Enemies.Any(e => !e.Dead && MinimalBrain.Distance(e.Position, p) < 600.0))}/{o.Self.Pets.Count} rage {me.UndyingFor:0.0} task {seat.Brain.Task} why {(seat.Brain as UtilityBrain)?.RetreatWhy}"));
    }

    /// <summary>What a cast went at, for the report: ground, self, ally hero, enemy hero, minion, neutral, turret or other.</summary>
    private string CastAtKind(Entity hero, uint target)
    {
        if (target == 0) return "ground";
        if (target == hero.NetId) return "self";
        if (!_world.Entities.TryGetValue(target, out var unit)) return "unknown";
        var side = unit.Team == hero.Team ? "ally" : "enemy";
        return unit.Kind switch
        {
            EntityKind.Hero => $"{side} hero",
            EntityKind.Minion => $"{side} minion",
            EntityKind.Monster or EntityKind.Neutral => "neutral",
            EntityKind.Turret => $"{side} turret",
            _ => $"{side} {unit.Kind}",
        };
    }

    // 1.0.0.150 (owner, 22 December 2026): one mind a team, and the map's walking distances, shared by every seat.
    private readonly Dictionary<Team, TeamMind> _minds = new();
    private WalkGrid? _walks;
    private WalkGrid? Walks => _walks ??= Walkable is { } walkable ? new WalkGrid(walkable) : null;

    private TeamMind MindOf(Team team)
    {
        if (!_minds.TryGetValue(team, out var mind)) _minds[team] = mind = new TeamMind(team, Walks,
            _seats.Values.Where(seat => seat.Participant.Team == team).Select(seat => (seat.Brain as UtilityBrain)?.Tuning).FirstOrDefault(tuning => tuning is not null))
        {
            Draw = _seats.Values.Where(seat => seat.Participant.Team == team).Select(seat => seat.Brain).OfType<UtilityBrain>().FirstOrDefault()?.StyleSeed ?? 0,
            Records = Referee,
        };
        return mind;
    }

    // --- the observation (Sundial's GameState::observe), from the seat's team view only ---

    internal Observation Observe(Seat seat, Entity hero, double now)
    {
        var participant = seat.Participant;
        var o = new Observation
        {
            Time = now,
            OwnFountain = MapDefinitions.TeamSpawn(hero.Team),
            EnemyFountain = MapDefinitions.TeamSpawn(hero.Team == Team.Order ? Team.Chaos : Team.Order),
            LaneId = seat.LaneId,
            Map = Map,
            Jungler = seat.Jungler,
            Brush = Brush,
            Walkable = Walkable,
            Walks = Walks,
            Mind = MindOf(hero.Team),
            Source = id => _world.Get(id),
        };
        o.Results.AddRange(seat.Results);
        var fair = seat.Brain is UtilityBrain { Tuning.FairEyes: true };
        foreach (var projectile in _spells.SharedProjectiles)
        {
            var shot = projectile.Snapshot;
            // 1.0.0.150: Draven's own Spinning Axe flying back to the placemarker on its landing point (CharScriptDraven.lua).
            if (shot.CasterNetId == hero.NetId && string.Equals(shot.SpellName, "DravenSpinningReturn", StringComparison.OrdinalIgnoreCase) &&
                _world.Get(shot.TargetNetId) is { } landing)
            {
                var point = new Position2(landing.Position.X, landing.Position.Z);
                var from = shot.Launched ? shot.Position : point;
                var left = shot.Speed is > 0.0 and < 10000.0 ? MinimalBrain.Distance(from, point) / shot.Speed : 0.0;
                o.Axes.Add((shot.MissileNetId, point, left + Math.Max(0.0, shot.CastWindupRemaining)));
                continue;
            }
            if (_world.Get(shot.CasterNetId) is not { } caster || caster.Team == hero.Team) continue;
            if (shot.Width > 0.0)
            {
                // A line missile (BbLineMissile): its own width and distance left once it flies.
                if (!shot.Launched || shot.RangeLeft <= 0.0 || shot.Speed <= 0.0 || shot.Speed >= 10000.0) continue;
                if (MinimalBrain.Distance(shot.Position, hero.Position) > 2000.0 || !Shows(o, hero.Team, shot.Position, fair)) continue;
                o.Shots.Add(new ShotView(shot.MissileNetId, shot.Position, shot.Direction, shot.Speed, shot.Width, shot.RangeLeft));
                continue;
            }
            // Amber Classic (owner, 17 December 2026: "the bots don't really side-step skillshots, they take them"; no dodge in two games): a
            // champion's other aimed flights (BbSpellProjectile) are seen too, from their cast's windup, when the slot's spell has a line width.
            if (caster.UnitType == UnitType.Hero && shot.Slot is >= 0 and <= 3 && shot.TargetNetId == hero.NetId)
            {
                // Amber Classic: a champion's spell cast at this bot, its windup left and its flight (instant when the spell has no missile speed).
                var flight = 0.0;
                try
                {
                    var data = _spells.SpellDataOf(caster, shot.Slot);
                    var from = shot.Launched ? shot.Position : new Position2(caster.Position.X, caster.Position.Z);
                    if (data.MissileSpeed is > 0.0 and < 10000.0) flight = MinimalBrain.Distance(from, hero.Position) / data.MissileSpeed;
                }
                catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or ArgumentException) { }
                if (!Shows(o, hero.Team, shot.Launched ? shot.Position : new Position2(caster.Position.X, caster.Position.Z), fair)) continue;
                o.Incoming.Add(new IncomingSpell(caster.NetId, (shot.Launched ? 0.0 : Math.Max(0.0, shot.CastWindupRemaining)) + flight));
                continue;
            }
            if (caster.UnitType != UnitType.Hero || shot.Slot is < 0 or > 3 || shot.TargetNetId != 0) continue;
            var dx = shot.Direction.X;
            var dz = shot.Direction.Z;
            var origin = shot.Origin.X == 0.0 && shot.Origin.Z == 0.0 ? new Position2(caster.Position.X, caster.Position.Z) : shot.Origin;
            // A ground cast's flight carries no heading of its own: the cast's target point gives it.
            if (dx * dx + dz * dz < 1e-6 && shot.CastInfo is { } info)
            {
                dx = info.TargetPosition.X - origin.X;
                dz = info.TargetPosition.Z - origin.Z;
            }
            var norm = Math.Sqrt(dx * dx + dz * dz);
            if (norm < 1e-6) continue;
            var heading = new Position2(dx / norm, dz / norm);
            try
            {
                var data = _spells.SpellDataOf(caster, shot.Slot);
                var width = BbChampionModule.RawCount(data, "SpellData*LineWidth");
                var speed = data.MissileSpeed;
                if (width <= 0.0 || speed <= 0.0 || speed >= 10000.0) continue;
                var range = data.CastRangeAt(Math.Max(1, shot.Rank));
                var from = shot.Launched ? shot.Position : origin;
                var left = shot.Launched ? range - MinimalBrain.Distance(origin, shot.Position) : range;
                if (left <= 0.0 || MinimalBrain.Distance(from, hero.Position) > 2000.0 || !Shows(o, hero.Team, from, fair)) continue;
                // One id per cast (a windup has no missile yet): the cast record's identity, so a recast is judged anew.
                var id = shot.MissileNetId != 0 ? shot.MissileNetId
                    : unchecked((uint)System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode((object?)shot.CastInfo ?? projectile) | 0x80000000u);
                o.Shots.Add(new ShotView(id, from, heading, speed, width, left, shot.Launched ? 0.0 : Math.Max(0.0, shot.CastWindupRemaining)));
            }
            catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or ArgumentException) { }
        }
        var lanes = MapDefinitions.Lanes;
        if (_waves is not null && seat.LaneId >= 0 && seat.LaneId < 3 && LaneName(seat.LaneId) is { } lane && lanes.Contains(lane))
            o.Lane.AddRange(_waves.LaneRoute(hero.Team, lane));
        if (_waves is not null && lanes.Count == 3 && RiftMap(Map))
            for (var index = 0; index < 3; index++)
                o.Lanes.Add(lanes.Contains(LaneName(index)!) ? _waves.LaneRoute(hero.Team, LaneName(index)!).ToList() : new List<Position2>());
        // Amber Classic (owner, 18 December 2026: the bots group to end the game, on the Twisted Treeline too): its two lanes, to move to.
        if (_waves is not null && lanes.Count == 2)
            foreach (var index in new[] { 0, 2 })
                if (LaneName(index) is { } side && lanes.Contains(side)) o.SideLanes[index] = _waves.LaneRoute(hero.Team, side).ToList();
        // Amber Classic: the Twisted Treeline's Shadow Altars, seen by both teams (TwistedTreelineScript's vision bubbles; their locks and
        // captures show on the map), the opening lock read as a lock until 2:00.
        if (Treeline is { } treeline)
            for (var index = 0; index < treeline.Altars.Count; index++)
            {
                var altar = treeline.Altars[index];
                o.Altars.Add(new AltarView
                {
                    Index = index, Position = altar.Position, Radius = Maps.TwistedTreelineScript.CaptureRadius, Owner = altar.Owner,
                    LockedUntil = Math.Max(altar.LockedUntil, Maps.TwistedTreelineScript.AltarUnlockSeconds), Capturing = altar.Capturing,
                    Progress = altar.Progress, CaptureSeconds = Maps.TwistedTreelineScript.CaptureSeconds,
                });
            }

        var self = o.Self;
        self.Unit = View(hero, hero, visible: true);
        o.Memory = Memory;
        // This game's attacks with these items, else what past games learned for the champion with these items (bots-memory.json).
        var itemsKey = BotMemory.Key(hero.ChampionName, hero.Inventory.Select(item => item?.ItemId ?? 0));
        self.AttackFactor = _hits.TryGetValue(hero.NetId, out var learned) && learned.Key == itemsKey && learned.Samples >= 3
            ? learned.FactorAt(now)
            : Memory?.Get(itemsKey)?.Factor ?? 1.0;
        self.UsesMana = hero.MaxMana > 0.0 && !EnergyChampions.Contains(hero.ChampionName);
        for (var slot = 0; slot < 4; slot++)
        {
            var spell = self.Spells[slot];
            spell.Rank = slot < hero.SpellRanks.Count ? hero.SpellRanks[slot] : 0;
            spell.Cooldown = slot < hero.SpellCooldowns.Count ? hero.SpellCooldowns[slot] : 0.0;
            spell.Ready = spell.Rank > 0 && spell.Cooldown <= 0.0;
            spell.Upgradeable = hero.SkillPoints > 0 && _spells.CanRankUp(hero, slot).Allowed;
            FillSpellData(hero, spell);
            // Ready also needs the mana (the spellbook's own gate does the rest and answers a refusal).
            // Energy is paid like mana (refusal bench, 18 December 2026: Shen's Q, W and E refused 124 times for "not enough mana").
            if (spell.Ready && (self.UsesMana || EnergyPools.Contains(hero.ChampionName)) && hero.Mana < spell.ManaCost) spell.Ready = false;
            // Amber Classic (refusal bench, 18 December 2026: Kassadin's Force Pulse, Evelynn's W, Xin Zhao's Q and Riven's R refused as
            // sealed; Sejuani's E, Tryndamere's W, Karma's R, Evelynn's Q and Soraka's Q refused by their script's CanCast): a sealed slot
            // and one whose script gate is closed (what greys the client's button) are not ready.
            if (spell.Ready && (hero.SpellSeals.IsSealed(false, slot) || !GateOpen(hero, slot))) spell.Ready = false;
        }
        for (var slot = 0; slot < 2 && slot < hero.SummonerSpells.Count; slot++)
        {
            var summoner = self.Summoners[slot];
            // Amber Classic (owner's game 599f0195, 20 December 2026): a slot can hold a name that is no summoner spell, Teleport's
            // "TeleportCancel" while it channels; reading it threw, and the whole brain fell back to the scripts for the rest of the game.
            summoner.Name = SummonerLoadout.TryCanonicalFromDisplay(hero.SummonerSpells[slot]) ?? hero.SummonerSpells[slot];
            summoner.Cooldown = slot < hero.SummonerCooldowns.Count ? hero.SummonerCooldowns[slot] : 0.0;
            summoner.Ready = summoner.Cooldown <= 0.0;
            summoner.Range = summoner.Name switch
            {
                "SummonerExhaust" => 650.0, "SummonerDot" => 600.0, "SummonerFlash" => 400.0, "SummonerSmite" => 625.0, _ => 0.0,
            };
        }
        foreach (var buff in hero.Buffs) self.Buffs.Add(buff.Name);
        self.FeastStacks = hero.Buffs.Where(buff => string.Equals(buff.Name, "Feast", StringComparison.OrdinalIgnoreCase))
            .Sum(buff => Math.Max(1, buff.Stacks));
        self.SkillPoints = hero.SkillPoints;
        self.EvolvePoints = hero.EvolvePoints;
        self.EvolveFlags = hero.EvolveFlags;
        self.Gold = hero.Gold;
        for (var index = 0; index < self.Items.Length && index < hero.Inventory.Count; index++)
        {
            self.Items[index] = hero.Inventory[index]?.ItemId ?? 0;
            if (index < 6 && self.Items[index] is HealthPotion or SightWard) self.Actives.Add(new ItemView { Slot = index + 4, Item = self.Items[index] });
        }
        self.CanShop = CanShop?.Invoke(hero) ?? false;
        self.Class = BrainBuilds.ClassOf(hero.ChampionName);
        self.Champion = hero.ChampionName;
        self.Deaths = seat.Stats.Deaths.Count;
        self.RespawnIn = hero.Alive ? 0.0 : Math.Max(0.0, hero.RespawnAt - _combat.CurrentTime);
        foreach (var person in People) if (person.Team != hero.Team) o.EnemyChampions.Add(person.ChampionName);
        foreach (var other in _seats.Values) if (other.Participant.Team != hero.Team && !People.Contains(other.Participant)) o.EnemyChampions.Add(other.Participant.ChampionName);
        o.Shop = ShopFor?.Invoke(hero);
        var gen1 = seat.Brain is UtilityBrain { Tuning.Gen1: true };
        o.Gen1 = gen1;
        if (gen1 && o.Shop is { } shop) shop.Gen1 = true;
        self.Casting = SpellWindup.IsWindingUp(hero) || hero.PendingCast is not null;
        self.Channeling = hero.ActiveScriptChannels > 0 || hero.CastChannelEndsIn is > 0.0;
        self.Zombie = hero.YorickRevival is not null;
        self.AttackWindup = hero.AttackTarget is uint swing && _world.Get(swing) is { } swung && _combat.HasCommittedWindup(hero, swung);
        self.AttackWait = Math.Max(0.0, hero.AttackCooldown);
        self.RecallReady = true;

        if (Jungle is not null)
            foreach (var camp in Jungle.Camps.Values)
            {
                var definition = camp.Definition;
                if (definition.SpawnPoints.Count == 0) continue;
                var at = new Position2(definition.GroupPosition.X, definition.GroupPosition.Z);
                o.Camps.Add(new CampView
                {
                    Index = definition.Number, Position = at,
                    Own = MinimalBrain.Distance(at, o.OwnFountain) < MinimalBrain.Distance(at, o.EnemyFountain),
                    RespawnDelay = definition.RespawnDelay,
                    BackAt = CampBackAt(participant, camp),
                    Walk = seat.Jungler ? CampWalk(definition.Number, at, hero.Position) : 0.0,
                    Monsters = MonstersOf(definition),
                    DownUntil = !camp.Active && camp.NextSpawnAt is { } next &&
                        definition.Roster.Any(name => name.Contains("Dragon", StringComparison.OrdinalIgnoreCase) ||
                            name.Contains("Worm", StringComparison.OrdinalIgnoreCase) || name.Contains("Spiderboss", StringComparison.OrdinalIgnoreCase)) ? next : 0.0,
                });
                if (definition.Roster.Any(name => name.Contains("Dragon", StringComparison.OrdinalIgnoreCase))) o.DragonCamp = definition.Number;
                // The new Twisted Treeline's Vilemaw (TT_Spiderboss) is that map's Baron: an epic camp the team takes together.
                if (definition.Roster.Any(name => name.Contains("Worm", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("Spiderboss", StringComparison.OrdinalIgnoreCase))) o.BaronCamp = definition.Number;
            }
        foreach (var unit in _world.Entities.Values)
        {
            if (ReferenceEquals(unit, hero)) continue;
            if (unit.Alive && unit.OwnerNetId == hero.NetId && unit.Kind != EntityKind.Hero)
            {
                o.Self.Pets.Add(new Position2(unit.Position.X, unit.Position.Z));
                o.Self.PetHealth.Add(unit.Health / Math.Max(1.0, unit.MaxHealth));
            }
            if (unit.Alive && unit.OwnerNetId == hero.NetId && unit.PetState?.Kind is Amberline.Simulation.Pets.CloneKind.ShacoClone or
                    Amberline.Simulation.Pets.CloneKind.LeblancImage or Amberline.Simulation.Pets.CloneKind.MordekaiserGhost)
            {
                o.Self.Clone = unit.NetId;
                o.Self.CloneAt = new Position2(unit.Position.X, unit.Position.Z);
            }
            if (unit.Alive && unit.OwnerNetId == hero.NetId && unit.ChampionName == "OriannaBall")
                o.Self.Ball = new Position2(unit.Position.X, unit.Position.Z);
            switch (unit.Kind)
            {
                case EntityKind.Hero:
                    if (unit.Team == hero.Team)
                    {
                        var ally = View(hero, unit, visible: true);
                        if (People.FirstOrDefault(person => ReferenceEquals(person.Hero, unit)) is { } person)
                        {
                            ally.Player = true;
                            // Amber Classic (owner, game 587): a person who brings Smite jungles, so no lane counts him (Lee Sin kept the
                            // Vayne bot out of the empty top lane).
                            if (HasSmite(person)) { ally.Jungler = true; ally.RoleLane = -1; }
                            else if (_peopleLanes.TryGetValue(person.PlayerId, out var peopleLane)) ally.RoleLane = peopleLane;
                        }
                        else
                            foreach (var other in _seats.Values)
                                if (ReferenceEquals(other.Participant.Hero, unit))
                                {
                                    ally.RoleLane = other.Jungler ? -1 : other.LaneId;
                                    ally.Jungler = other.Jungler;
                                    ally.Kit = other.Kit;
                                    ally.Task = other.Brain.Task;
                                }
                        o.Allies.Add(ally);
                    }
                    else if (!unit.Alive)
                    {
                        o.EnemiesDead++;
                        o.DeadEnemies.Add(unit.NetId);
                        o.EnemyRespawns[unit.NetId] = Math.Max(0.0, unit.RespawnAt - now);
                    }
                    else if (Sees(participant, unit))
                    {
                        var sighted = View(hero, unit, visible: true);
                        sighted.FlashDown = FlashSeen(hero.Team, unit, o.Time);
                        o.Enemies.Add(sighted);
                    }
                    break;
                case EntityKind.Minion when unit.Alive && unit.MinionLane is not null:
                    if (unit.Team == hero.Team) o.Minions.Add(View(hero, unit, visible: true));
                    else if (Sees(participant, unit)) o.Minions.Add(View(hero, unit, visible: true));
                    break;
                // A health relic: the Crystal Scar's, and ARAM's on Map3 (Amber Classic, the same OdinShieldRelic character). 1.0.0.150: before
                // the camps' monsters, because ARAM's relics are camps of the map's neutral script (EntityKind.Neutral): filed with the
                // monsters, no ARAM bot ever went for one (owner, 21 December 2026).
                case EntityKind.Minion or EntityKind.Monster or EntityKind.Neutral when unit.Alive && Map is GameMaps.CrystalScar or GameMaps.Tutorial &&
                                            unit.Buffs.Any(buff => buff.Name == "OdinShieldRelicAura"):
                    if (Sees(participant, unit)) o.Relics.Add(View(hero, unit, visible: true));
                    break;
                // The jungle's camps spawn their monsters as EntityKind.Neutral (JungleScheduler); a script's monster is EntityKind.Monster.
                case EntityKind.Monster or EntityKind.Neutral when unit.Alive && Jungle is not null && Jungle.TryGetMember(unit.NetId, out var member):
                    if (Sees(participant, unit))
                    {
                        var monster = View(hero, unit, visible: true);
                        monster.Lane = member.CampId;
                        o.Monsters.Add(monster);
                    }
                    break;
                case EntityKind.Ward when unit.Alive && unit.Team == hero.Team:
                    o.Wards.Add(new Position2(unit.Position.X, unit.Position.Z));
                    break;
                case EntityKind.Turret or EntityKind.Inhibitor or EntityKind.Nexus:
                    // Structures always appear, as the client draws them in fog; an enemy one's live values only while seen.
                    var seen = unit.Team == hero.Team || Sees(participant, unit);
                    o.Structures.Add(View(hero, unit, seen));
                    break;
            }
        }
        // Sundial's Crystal Scar stand-in (server.bot.utility.dominion-policy): a point its team does not hold, the nearest to its
        // fountain or, for the team's second seat of three, the second nearest (measured from the fountain, so the choice holds while it
        // walks), for the third the contested middle one; its lane runs from its fountain to that point, or to the enemy fountain when its team holds them all.
        if (Map == GameMaps.CrystalScar)
        {
            var open = _world.Entities.Values
                .Where(unit => unit.Alive && unit.ChampionName == "OdinNeutralGuardian" && unit.Team != hero.Team)
                .OrderBy(unit => MinimalBrain.Distance(unit.Position, o.OwnFountain)).ThenBy(unit => unit.NetId).ToList();
            // Amber Classic (owner, 17 December 2026: "the bots walk too close to the Dominion turret"; Yorick stayed under one at 4:50):
            // a point the other team holds shoots (its guardian runs the shipped tower tree), so the brain sees it as a turret it cannot hit.
            foreach (var guard in _world.Entities.Values)
            {
                if (!guard.Alive || guard.ChampionName != "OdinNeutralGuardian") continue;
                // Amber Classic (18 December 2026): its reach is the guardian AI's 600, centre to centre (GuardianTurretAi.Reach), less the
                // radii the brain adds; the record's 0 had made it 850.
                var point = new UnitView
                {
                    Id = guard.NetId, Kind = UnitKind.Turret, Team = guard.Team, Position = guard.Position, Guardian = true,
                    AttackRange = Math.Max(0.0, Amberline.Simulation.BehaviorTrees.GuardianTurretAi.Reach - 100.0 - hero.Radius),
                    AttackDamage = guard.AttackDamage, Radius = 100.0, Health = guard.Health,
                    MaxHealth = guard.MaxHealth, HealthAtAttack = guard.Health, Targetable = false, RoleLane = -1,
                    Garrisoned = guard.Buffs.Any(b => b.Name == "SummonerOdinGarrison"),
                    GarrisonDebuffed = guard.Buffs.Any(b => b.Name == "SummonerOdinGarrisonDebuff"),
                    Meter = guard.MaxMana <= 0.0 ? 0.0 : guard.Team switch
                    {
                        Team.Order => 100.0 * guard.Mana / guard.MaxMana,
                        Team.Chaos => -100.0 * guard.Mana / guard.MaxMana,
                        _ => 200.0 * (guard.Mana / guard.MaxMana - 0.5),
                    },
                    Quest = guard.Buffs.Any(b => b.Name == "OdinQuestIndicator"),
                };
                o.Points.Add(point);
                if (guard.Team != hero.Team && guard.Team != Team.Neutral) o.Structures.Add(point);
            }
            o.OwnNexus = _combat.DominionNexusHealth(hero.Team);
            o.EnemyNexus = _combat.DominionNexusHealth(hero.Team == Team.Order ? Team.Chaos : Team.Order);
            foreach (var e in o.Enemies)
                if (_world.Get(e.Id) is { } enemy && _spells.CaptureChannelTarget(enemy) is { } channeled) e.Capturing = channeled.NetId;
            // Amber Classic (owner, 18 December 2026: "one bot captures while the other defends it"): its teammates' channels too.
            foreach (var a in o.Allies)
                if (_world.Get(a.Id) is { } ally && _spells.CaptureChannelTarget(ally) is { } held) a.Capturing = held.NetId;
            o.Lane.Clear();
            o.Lane.Add(o.OwnFountain);
            if (open.Count > 0)
            {
                // Amber Classic (owner, 17 December 2026: "the bots don't care about the top point"): every third seat of the team takes
                // the open point the two fountains are nearest to sharing (the windmill at the top, else the drill at the bottom).
                var contested = open.OrderBy(unit => Math.Abs(MinimalBrain.Distance(unit.Position, o.OwnFountain) -
                        MinimalBrain.Distance(unit.Position, o.EnemyFountain)))
                    .ThenByDescending(unit => unit.Position.Z).First();
                var point = seat.TeamIndex % 3 == 2 ? contested : open[Math.Min(seat.TeamIndex % 3, open.Count - 1)];
                // Amber Classic (owner, 18 December 2026, game 589: Skarner walked past an open point to his own, then came back to it): an
                // open point it passes is taken first.
                var mates = _world.Entities.Values.Where(u => u.Kind == EntityKind.Hero && u.Alive && u.Team == hero.Team && !ReferenceEquals(u, hero))
                    .Select(u => u.Position).ToList();
                var foes = o.Enemies.Where(e => !e.Dead).Select(e => e.Position).ToList();
                // Amber Classic (owner, 18 December 2026, game 622: "the bots hesitated to capture"; Kog'Maw, Mundo and Nidalee went capture /
                // retreat every second or two for 20 to 30 s in front of a point more enemies stood at): a point with more enemy heroes in
                // sight within 1200 than its side can bring (its teammates within 1500, and itself) is left for an open point that is not,
                // the nearest to it, kept 8 s.
                bool Guarded(Entity p) => foes.Count(f => MinimalBrain.Distance(f, p.Position) < 1200.0) >
                    mates.Count(m => MinimalBrain.Distance(m, p.Position) < 1500.0) + 1;
                if (seat.PointHold is { } hold && now < hold.Until && open.FirstOrDefault(u => u.NetId == hold.Id) is { } held) point = held;
                else if (Guarded(point) && open.Where(u => !Guarded(u)).OrderBy(u => MinimalBrain.Distance(u.Position, hero.Position)).FirstOrDefault() is { } other)
                {
                    point = other;
                    seat.PointHold = (other.NetId, now + 8.0);
                }
                var passing = PassingPoint(hero.Position, point.Position, open.Select(u => (u.NetId, u.Position)).ToList(), mates, foes);
                if (passing is { } by) point = open.First(u => u.NetId == by);
                o.Capture = point.NetId;
                o.CaptureAt = point.Position;
                o.Lane.Add(point.Position);
            }
            else o.Lane.Add(o.EnemyFountain);
        }
        // The last-hit forecast needs the attackers, so it runs once every unit is in.
        foreach (var minion in o.Minions)
            if (minion.Team != hero.Team) ForecastHits(hero, minion, gen1);
        return o;
    }

    /// <summary>
    /// Amber Classic (owner, 18 December 2026): an open point within 1000 of the bot, nearer than the one it goes to, with no teammate within
    /// 800 of it and no enemy hero in sight within 1200: the bot takes it on the way. Null when none.
    /// </summary>
    internal static uint? PassingPoint(Position2 me, Position2 target, IReadOnlyList<(uint Id, Position2 At)> open,
        IReadOnlyList<Position2> mates, IReadOnlyList<Position2> foes)
    {
        var toTarget = MinimalBrain.Distance(me, target);
        foreach (var (id, at) in open.OrderBy(p => MinimalBrain.Distance(p.At, me)))
        {
            var d = MinimalBrain.Distance(at, me);
            if (d > 1000.0 || d >= toTarget - 1.0) continue;
            if (mates.Any(m => MinimalBrain.Distance(m, at) < 800.0) || foes.Any(f => MinimalBrain.Distance(f, at) < 1200.0)) continue;
            return id;
        }
        return null;
    }

    // 1.0.0.150 (owner, 21 December 2026): what a player knows of the camps: when a team last saw one of a camp's monsters alive, and the
    // statistics of the monsters that last came up there.
    private readonly Dictionary<(Team Team, int Camp), double> _campSeen = new();
    private readonly Dictionary<int, (uint First, CampMonster[] Rows)> _campMonsters = new();

    /// <summary>When a camp comes back, for the team that had one of its monsters in sight as the last one fell; 0 when it is up or the team
    /// did not see it fall.</summary>
    private double CampBackAt(SessionParticipant participant, Amberline.Simulation.Neutral.NeutralCampState camp)
    {
        // Asked outside a step's pass (the checks), nothing is kept.
        if (SightNow is null) return ReadCampBackAt(participant, camp);
        var key = (participant.Team, camp.Definition.Number);
        if (!_campBackNow.TryGetValue(key, out var back)) _campBackNow[key] = back = ReadCampBackAt(participant, camp);
        return back;
    }

    private double ReadCampBackAt(SessionParticipant participant, Amberline.Simulation.Neutral.NeutralCampState camp)
    {
        var now = _combat.CurrentTime;
        var key = (participant.Team, camp.Definition.Number);
        var living = Jungle!.MembersForCamp(camp.Definition.Number).Where(member => member.Entity.Alive).ToList();
        if (living.Count > 0)
        {
            if (living.Any(member => Sees(participant, member.Entity))) _campSeen[key] = now;
            if (!_campMonsters.TryGetValue(camp.Definition.Number, out var known) || known.First != camp.MemberNetIds[0])
                _campMonsters[camp.Definition.Number] = (camp.MemberNetIds[0], living.Select(member => new CampMonster(member.Entity.MaxHealth,
                    member.Entity.AttackDamage, member.Entity.Armor, member.Stats.AttackPeriod > 0.0 ? 1.0 / member.Stats.AttackPeriod : 0.6)).ToArray());
            return 0.0;
        }
        if (camp.Active || camp.NextSpawnAt is not { } next || !_campSeen.TryGetValue(key, out var seen)) return 0.0;
        // Seen within two decisions of its fall.
        return next - camp.Definition.RespawnDelay - seen <= CampSeenLate ? next : 0.0;
    }

    private const double CampSeenLate = 1.0;

    /// <summary>The camp's monsters as they last came up; before the first time, their character records'.</summary>
    private CampMonster[] MonstersOf(Amberline.Simulation.Neutral.CampDefinition camp)
    {
        if (_campMonsters.TryGetValue(camp.Number, out var known)) return known.Rows;
        var rows = camp.Roster.Select(name => Amberline.Simulation.Neutral.NeutralStatsCalculator.Calculate(Amberline.Data.GameData.Default, name))
            .Select(stats => new CampMonster(stats.Hp, stats.AttackDamage, stats.Armor, 1.0 / stats.AttackPeriod)).ToArray();
        _campMonsters[camp.Number] = (0, rows);
        return rows;
    }

    // 1.0.0.150 (owner, 21 December 2026: "use the grid for the bots"): the walk to each camp from anywhere, over the server's navigation
    // grid (the client's own file): one distance field a camp, worked out once, on cells of 100.
    private readonly Dictionary<int, float[]> _campFields = new();
    private const double FieldCell = 100.0, FieldFrom = -500.0;
    private const int FieldSide = 170;

    internal double CampWalk(int camp, Position2 at, Position2 from)
    {
        if (Walkable is null) return 0.0;
        if (!_campFields.TryGetValue(camp, out var field)) _campFields[camp] = field = WalkField(at, Walkable);
        var cell = FieldIndex(from);
        var best = float.MaxValue;
        // A hero by a wall may stand in a cell whose middle is not walkable: its neighbours count too.
        for (var dj = -1; dj <= 1; dj++)
            for (var di = -1; di <= 1; di++)
            {
                var (i, j) = (cell % FieldSide + di, cell / FieldSide + dj);
                if (i >= 0 && j >= 0 && i < FieldSide && j < FieldSide && field[j * FieldSide + i] is var walk && walk < float.MaxValue)
                    best = Math.Min(best, walk + (di == 0 && dj == 0 ? 0f : (float)FieldCell));
            }
        return best < float.MaxValue ? Math.Max(best, MinimalBrain.Distance(from, at)) : 0.0;
    }

    private static int FieldIndex(Position2 p) =>
        Math.Clamp((int)((p.Z - FieldFrom) / FieldCell), 0, FieldSide - 1) * FieldSide + Math.Clamp((int)((p.X - FieldFrom) / FieldCell), 0, FieldSide - 1);

    private static float[] WalkField(Position2 to, Func<Position2, bool> walkable)
    {
        var field = new float[FieldSide * FieldSide];
        Array.Fill(field, float.MaxValue);
        var open = new PriorityQueue<int, float>();
        var start = FieldIndex(to);
        field[start] = 0f;
        open.Enqueue(start, 0f);
        while (open.TryDequeue(out var c, out var cost))
        {
            if (cost > field[c]) continue;
            for (var dj = -1; dj <= 1; dj++)
                for (var di = -1; di <= 1; di++)
                {
                    var (i, j) = (c % FieldSide + di, c / FieldSide + dj);
                    if ((di == 0 && dj == 0) || i < 0 || j < 0 || i >= FieldSide || j >= FieldSide) continue;
                    var next = cost + (float)FieldCell * (di != 0 && dj != 0 ? 1.4142f : 1f);
                    var n = j * FieldSide + i;
                    if (next >= field[n] || !walkable(new Position2(FieldFrom + (i + 0.5) * FieldCell, FieldFrom + (j + 0.5) * FieldCell))) continue;
                    field[n] = next;
                    open.Enqueue(n, next);
                }
        }
        return field;
    }

    private UnitView View(Entity observer, Entity unit, bool visible)
    {
        var view = new UnitView
        {
            Id = unit.NetId,
            Kind = unit.Kind switch
            {
                EntityKind.Hero => UnitKind.Hero,
                EntityKind.Turret => UnitKind.Turret,
                EntityKind.Inhibitor => UnitKind.Inhibitor,
                EntityKind.Nexus => UnitKind.Nexus,
                EntityKind.Monster or EntityKind.Neutral => UnitKind.Monster,
                _ => UnitKind.Minion,
            },
            Team = unit.Team,
            Visible = visible,
            Dead = !unit.Alive,
            Lane = unit.MinionLane switch { "L" => 0, "C" => 1, "R" => 2, _ => -1 },
            Position = unit.Position,
            Radius = HitRadius.Of(unit),
            Class = unit.Kind == EntityKind.Hero ? BrainBuilds.ClassOf(unit.ChampionName) : null,
            Champion = unit.Kind == EntityKind.Hero ? unit.ChampionName : null,
            RoleLane = unit.Kind == EntityKind.Hero ? BotController.RoleLaneIndex(unit.ChampionName)
                : RiftMap(Map) ? LaneOfStructure(unit) : LaneOfSideStructure(unit),
        };
        // A structure's fixed values are the client's own map data, known without sight: its reach, size and health pool.
        if (unit.Kind is EntityKind.Turret or EntityKind.Inhibitor or EntityKind.Nexus)
        {
            view.AttackRange = unit.AttackRange;
            view.MaxHealth = unit.MaxHealth;
            view.Health = unit.MaxHealth;
            view.Armor = unit.Armor;
            view.Shrine = unit.Kind == EntityKind.Turret && TurretRules.IsShrineTurret(unit);
        }
        if (!visible)
        {
            // Unseen: not a target for a click the session would refuse.
            view.Targetable = false;
            view.HealthAtAttack = view.Health;
            return view;
        }
        // 1.0.0.150 (22 December 2026): an invulnerable champion can be struck for nothing (Kayle's Intervention, as on Riot's server); its aura
        // is there for all to see, so a bot spends nothing on it and turns to someone else until it ends.
        view.Targetable = unit.Alive && _combat.IsTargetable(unit, observer) &&
            !(unit.Kind == EntityKind.Hero && unit.Team != observer.Team &&
              unit.AnyBuffOrStatus(buff => buff.Type == BuffType.Invulnerability || buff.Payload.Invulnerable));
        view.Health = unit.Health;
        view.MaxHealth = unit.MaxHealth;
        view.HealthAtAttack = unit.Health;
        view.Mana = unit.Mana;
        view.MaxMana = unit.MaxMana;
        view.Level = unit.Level;
        view.AttackRange = unit.AttackRange;
        view.AttackDamage = unit.AttackDamage;
        if (!unit.Alive && unit.Kind == EntityKind.Hero && unit.Team == observer.Team) view.BackIn = Math.Max(0.0, unit.RespawnAt - _combat.CurrentTime);
        view.AttackPeriod = unit.AttackPeriod;
        view.CritChance = unit.CritChance;
        view.CritMultiplier = unit.CritMultiplier;
        view.Armor = unit.Armor;
        view.SpellBlock = unit.SpellBlock;
        view.MoveSpeed = unit.Speed;
        view.Melee = unit.AttackRange <= 300.0;
        view.AttackTarget = unit.AttackTarget ?? 0;
        view.Recalling = unit.Kind == EntityKind.Hero && unit.Buffs.Any(buff => buff.Name.StartsWith("Recall", StringComparison.Ordinal));
        view.Smite = unit.Kind == EntityKind.Hero && unit.SummonerSpells.Any(name => SummonerLoadout.TryCanonicalFromDisplay(name) == "SummonerSmite");
        view.Channeling = unit.Kind == EntityKind.Hero && !view.Recalling && (unit.ActiveScriptChannels > 0 || unit.CastChannelEndsIn is > 0.0);
        // Amber Classic (owner, 18 December 2026: "the bots must know their spells"): Immobile was never filled, so every rule that waits for or
        // follows up a stun or root (the combo hold, pinned targets, skill shots on a held hero) never saw one. The test the summoner spells use
        // (SummonerCoreSpells.CannotMove): a running forced move other than Fear, or a stun, snare, sleep, net or suppression, or MovementDisabled.
        view.Immobile = unit.ForcedMove is { Completed: false, Effect: not "Fear" } ||
            unit.AnyBuffOrStatus(buff => buff.Payload.MovementDisabled ||
                buff.Type is BuffType.Stun or BuffType.Snare or BuffType.Sleep or BuffType.Net or BuffType.Suppression);
        if (unit.Kind == EntityKind.Hero)
            foreach (var buff in unit.Buffs)
            {
                view.Buffs.Add(buff.Name);
                if (buff.Name == "UndyingRage") view.UndyingFor = Math.Max(view.UndyingFor, buff.ExpiresAt);
                else if (buff.Name == "ChronoShift") view.RevivesFor = Math.Max(view.RevivesFor, buff.ExpiresAt);
                else if (buff.Name == "ZhonyasRingShield") (view.InvulnerableFor, view.Stasis) = (Math.Max(view.InvulnerableFor, buff.ExpiresAt), true);
                else if (buff.Type == BuffType.Invulnerability || buff.Payload.Invulnerable) view.InvulnerableFor = Math.Max(view.InvulnerableFor, buff.ExpiresAt);
            }
        else
            // Of a minion's or a monster's buffs the brain reads only Sonic Wave's mark, which Lee Sin's second Q flies to.
            foreach (var buff in unit.Buffs)
                if (buff.Name is "BlindMonkQOne" or "BlindMonkQOneChaos") view.Buffs.Add(buff.Name);
        view.Venom = unit.Kind == EntityKind.Hero ? unit.Buffs.Where(buff => string.Equals(buff.Name, "DeadlyVenom", StringComparison.OrdinalIgnoreCase))
            .Sum(buff => Math.Max(1, buff.Stacks)) : 0;
        view.StormMarks = unit.Kind == EntityKind.Hero ? unit.Buffs.Where(buff => string.Equals(buff.Name, "KennenMarkofStorm", StringComparison.OrdinalIgnoreCase))
            .Sum(buff => Math.Max(1, buff.Stacks)) : 0;
        view.Hemorrhage = unit.Kind == EntityKind.Hero ? unit.Buffs.Where(buff => string.Equals(buff.Name, "DariusHemo", StringComparison.OrdinalIgnoreCase))
            .Sum(buff => Math.Max(1, buff.Stacks)) : 0;
        if (unit.Kind == EntityKind.Hero)
        {
            view.AbilityPower = unit.AbilityPower;
            view.Kills = unit.ChampionKills;
            view.Deaths = unit.ChampionDeaths;
            view.Gold = unit.Team == observer.Team || !FairFor(observer) ? unit.MatchStatistics.GoldEarned : GoldGuessed(unit);
            view.Human = People.Any(person => ReferenceEquals(person.Hero, unit));
        }
        if (unit.Team == observer.Team || !FairFor(observer)) view.Path.AddRange(unit.Waypoints);
        else if (unit.Waypoints.Count > 0)
        {
            // Of an enemy's walk one sees which way he goes, not where he has clicked.
            var next = unit.Waypoints[0];
            for (var i = 1; i < unit.Waypoints.Count && MinimalBrain.Distance(unit.Position, next) < 60.0; i++) next = unit.Waypoints[i];
            var way = MinimalBrain.Distance(unit.Position, next);
            if (way > 1.0) view.Path.Add(new Position2(unit.Position.X + (next.X - unit.Position.X) * WalkSeen / way, unit.Position.Z + (next.Z - unit.Position.Z) * WalkSeen / way));
        }
        return view;
    }

    private const double WalkSeen = 500.0;

    private bool FairFor(Entity observer) => _seats.Values.Any(seat => ReferenceEquals(seat.Participant.Hero, observer) && seat.Brain is UtilityBrain { Tuning.FairEyes: true });

    /// <summary>What a player makes of an enemy's gold from the scoreboard: the gold all have, his minions and his kills at what they are worth.</summary>
    private double GoldGuessed(Entity hero) => 475.0 + CombatService.PassiveGoldPerSecond * Math.Max(0.0, _combat.CurrentTime - CombatService.PassiveGoldDelay) +
        22.0 * hero.LaneMinionsKilled + 25.0 * hero.NeutralMinionsKilled + 300.0 * hero.ChampionKills;

    /// <summary>How far ahead the last-hit forecast looks, and the hand's delay between seeing the moment and clicking it.</summary>
    private const double ForecastSeconds = 4.0, ClickDelay = 0.06, ForecastReach = 2000.0;

    /// <summary>
    /// Reconstruction (Sundial's Combat::health_at_attack, server.bot.utility.last-hits): the minion's health when a basic attack the
    /// bot orders now would land, and the hits it will take in the next seconds. An estimate from what the bot's client shows (who attacks
    /// whom, the shots in the air), not the server's rolls.
    /// <para>1.0.0.150 (owner, 21 December 2026): a swing counted as soon as its wind-up could start in time, so the forecast fell too low, went
    /// back up when the swing had not landed, and the bot struck a minion one hit too early. Each hit now counts when it lands.</para>
    /// </summary>
    private void ForecastHits(Entity hero, UnitView minion, bool gen1)
    {
        minion.HealthAtAttack = minion.Health;
        minion.Incoming.Clear();
        var distance = MinimalBrain.Distance(hero.Position, minion.Position);
        if (distance > ForecastReach) return;
        var reach = hero.AttackRange + hero.Radius + minion.Radius;
        var flight = hero.AttackRange > 300.0 && hero.MissileSpeed > 0.0 ? Math.Min(distance, reach) / hero.MissileSpeed : 0.0;
        var walk = Math.Max(0.0, distance - reach) / Math.Max(1.0, hero.Speed);
        minion.LandsIn = ClickDelay + walk + Math.Max(0.1, hero.AttackWindup) + flight;
        double Taken(double damage, DamageType type) => type switch
        {
            DamageType.Physical => damage * 100.0 / (100.0 + Math.Max(0.0, minion.Armor)),
            DamageType.Magic => damage * 100.0 / (100.0 + Math.Max(0.0, minion.SpellBlock)),
            _ => damage,
        };
        // Amber Classic (owner, 17 December 2026: the bots "miss their last hits"): the hits already on their way count first, each when
        // it lands (the rest of its wind-up, then its shot's flight); before, a caster minion's shot in the air was not counted, so the bot
        // swung at a minion that died before its hit arrived.
        foreach (var hit in _combat.PendingHitsOn(minion.Id))
        {
            if (hit.SourceNetId == hero.NetId && hit.WindupRemaining > 0.0) continue;
            minion.Incoming.Add((Math.Max(0.0, hit.WindupRemaining) +
                (hit.MissileSpeed > 0.0 ? MinimalBrain.Distance(hit.ProjectilePosition, minion.Position) / hit.MissileSpeed : 0.0),
                Taken(hit.Damage, hit.DamageType)));
        }
        // Then the next swings of each other attacker: its cooldown (which runs from the start of a swing), its wind-up, its shot's flight.
        foreach (var attacker in _world.Entities.Values)
        {
            if (!attacker.Alive || attacker.AttackTarget != minion.Id || ReferenceEquals(attacker, hero) || attacker.Team == minion.Team)
                continue;
            var from = MinimalBrain.Distance(attacker.Position, minion.Position);
            var shot = attacker.AttackRange > 300.0 && attacker.MissileSpeed > 0.0 ? from / attacker.MissileSpeed : 0.0;
            var swing = attacker.AttackDamage * 100.0 / (100.0 +
                (attacker.UnitType == UnitType.Turret && !gen1 ? 1.0 - attacker.ArmorPenetrationPercent : 1.0) * Math.Max(0.0, minion.Armor));
            var period = Math.Max(0.4, attacker.AttackPeriod);
            for (var at = Math.Max(0.0, attacker.AttackCooldown) + Math.Max(0.0, attacker.AttackWindup) + shot; at <= ForecastSeconds; at += period)
                minion.Incoming.Add((at, swing));
        }
        minion.Incoming.Sort(static (a, b) => a.At.CompareTo(b.At));
        minion.HealthAtAttack = minion.HealthAt(minion.LandsIn);
    }

    internal const int HealthPotion = 2003, SightWard = 2044;

    /// <summary>The 1.0.0.132 roster's energy champions: their pool is no mana.</summary>
    // Amber Classic (bots-report review, 17 December 2026: Tryndamere spent 14-19% of his games waiting in the fountain, his fury never reaching
    // the 80% "mana" the heal waits for): energy, fury, heat, rage and health-cost champions are not mana users.
    /// <summary>Champions whose spells cost energy, drawn from the mana bar.</summary>
    private static readonly HashSet<string> EnergyPools = new(StringComparer.OrdinalIgnoreCase) { "Akali", "Kennen", "LeeSin", "Shen", "Zed" };

    private static readonly HashSet<string> EnergyChampions = new(StringComparer.OrdinalIgnoreCase)
    {
        "Akali", "Kennen", "LeeSin", "Shen", "Zed", "Tryndamere", "Renekton", "Rumble", "Mordekaiser", "Vladimir", "Katarina", "Garen",
        "DrMundo", "Shyvana", "Riven", "Rengar", "Zac", "Aatrox",
    };

    /// <summary>The slot's spell data the brain aims by (BotCast reads the same keys for the scripted bots).</summary>
    private void FillSpellData(Entity hero, SpellView view)
    {
        try
        {
            var spell = _spells.SpellDataOf(hero, view.Slot);
            var rank = Math.Max(view.Rank, 1);
            // A record's values are the same at every decision: read once per hero, slot, record, rank and targeting, then copied.
            var overridden = hero.SpellTargetingOverrides.TryGetValue(view.Slot, out var aim) ? aim : (int?)null;
            if (_spellReads.TryGetValue((hero.NetId, view.Slot), out var read) && ReferenceEquals(read.Spell, spell) && read.Rank == rank && read.Aim == overridden)
            {
                view.TakeRecord(read.View);
                view.ManaCost = SpellSystem.SlotResourceCost(hero, view.Slot, BaseCost(spell, rank));
                return;
            }
            view.Name = spell.Name;
            view.Targeting = overridden ?? BbChampionModule.RawCount(spell, "SpellData*TargettingType");
            view.Flags = unchecked((int)(long)BbSpellTargeting.Flags(spell));
            view.Range = spell.CastRangeAt(rank);
            view.DisplayRange = BbChampionModule.RawCount(spell, "SpellData*CastRangeDisplayOverride");
            view.Radius = spell.CastRadius;
            view.LineWidth = BbChampionModule.RawCount(spell, "SpellData*LineWidth");
            view.ConeAngle = spell.Raw.TryGetValue(Amberline.Data.InibinReader.KeyHash("SpellData*CastConeAngle"), out var coneAngle) && coneAngle.IsNumeric ? coneAngle.AsDouble() : 45.0;
            view.ConeDistance = view.Targeting == 3 ? spell.Raw.TryGetValue(Amberline.Data.InibinReader.KeyHash("SpellData*CastConeDistance"), out var coneDistance) && coneDistance.IsNumeric ? coneDistance.AsDouble() : 400.0 : 0.0;
            view.MissileSpeed = spell.MissileSpeed;
            view.CastType = BbChampionModule.CastType(spell);
            view.CastTime = spell.CastTime;
            // Amber Classic (owner, 18 December 2026: "growing mana costs, Kassadin R, Swain R"): the cost the server charges now, with the
            // increment a script set on the slot (BBSetPARCostInc: Rift Walk doubles per stack) and the multiplicative one.
            view.ManaCost = SpellSystem.SlotResourceCost(hero, view.Slot, BaseCost(spell, rank));
            view.Rank1Cooldown = spell.Cooldowns.Count == 0 ? 0.0 : spell.Cooldowns[0];
            view.Amount = Amberline.Simulation.Spells.Champions.ChampionSpellSupport.RawNumber(spell, $"SpellData*Effect1Level{rank}Amount");
            view.Coefficient = Amberline.Simulation.Spells.Champions.ChampionSpellSupport.RawNumber(spell, "SpellData*Coefficient");
            view.Amount2 = Amberline.Simulation.Spells.Champions.ChampionSpellSupport.RawNumber(spell, $"SpellData*Effect2Level{rank}Amount");
            view.Effect = SpellEffects.Of(spell.Name);
            view.Facts = SpellKnowledge.Of(spell.Name);
            view.RankDamage = RankDamage(view.Facts.Damage, rank, view.Slot == 3 ? 3 : 5,
                (n, r) => Amberline.Simulation.Spells.Champions.ChampionSpellSupport.RawNumber(spell, $"SpellData*Effect{n}Level{r}Amount"));
            var kept = new SpellView();
            kept.TakeRecord(view);
            _spellReads[(hero.NetId, view.Slot)] = (spell, rank, overridden, kept);
        }
        catch (Exception exception) when (exception is KeyNotFoundException or InvalidOperationException or ArgumentException or IOException)
        {
            // A slot without readable data stays unaimed: the brain never casts it.
            view.Targeting = -1;
        }
    }

    private readonly Dictionary<(uint Hero, int Slot), (Amberline.Data.SpellData Spell, int Rank, int? Aim, SpellView View)> _spellReads = new();

    private static double BaseCost(Amberline.Data.SpellData spell, int rank) =>
        spell.ManaCosts.Count == 0 ? 0.0 : spell.ManaCosts[Math.Min(rank, spell.ManaCosts.Count) - 1];

    private readonly Dictionary<string, int> _turretLanes = new(StringComparer.Ordinal);

    // A turret's name is read once: every seat looks at every structure at every decision.
    private int LaneOfStructure(Entity unit)
    {
        if (unit.Kind != EntityKind.Turret) return LaneOfStructure(unit.Kind, unit.Name ?? "");
        var name = unit.Name ?? "";
        if (!_turretLanes.TryGetValue(name, out var lane)) _turretLanes[name] = lane = LaneOfStructure(unit.Kind, name);
        return lane;
    }

    /// <summary>
    /// A structure's lane from its map name (0 L, 1 C, 2 R, -1 the base). Summoner's Rift's <c>_C_</c> turrets are not all mid:
    /// C_01 and C_02 guard the nexus, C_06 and C_07 the top and bottom inhibitors (MapDefinitions' prerequisites put C_06 before
    /// L_02 and C_07 before R_02); an inhibitor is Barracks_T1_L1 or Inhibitor_T1_Top.
    /// </summary>
    internal static int LaneOfStructure(EntityKind kind, string name)
    {
        if (kind == EntityKind.Inhibitor)
        {
            if (name.Contains("_L1", StringComparison.Ordinal) || name.EndsWith("Top", StringComparison.Ordinal)) return 0;
            if (name.Contains("_C1", StringComparison.Ordinal) || name.EndsWith("Mid", StringComparison.Ordinal)) return 1;
            if (name.Contains("_R1", StringComparison.Ordinal) || name.EndsWith("Bot", StringComparison.Ordinal)) return 2;
            return -1;
        }
        if (kind != EntityKind.Turret) return -1;
        // Turret_T1_L_03_A: the lane letter, then the number.
        var parts = name.Split('_');
        if (parts.Length < 4 || !parts[0].Equals("Turret", StringComparison.Ordinal)) return -1;
        var number = int.TryParse(parts[3], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : 0;
        return parts[2] switch
        {
            "L" => 0,
            "R" => 2,
            "C" => number switch { 1 or 2 => -1, 6 => 0, 7 => 2, _ => 1 },
            _ => -1,
        };
    }

    /// <summary>Off Summoner's Rift only an <c>_L_</c> or <c>_R_</c> turret (and an L or R inhibitor) belongs to a lane; the rest is the base's.</summary>
    /// <summary>
    /// A spell's damage at its rank from the scripts' reading at the top rank (5, ultimate 3; SpellKnowledge) and the spell data's
    /// EffectN amounts. The amount whose top value explains half to all of the read damage is the spell's base: the damage at this rank
    /// is the read damage less that top value plus this rank's (the rest, an attack-damage or mana share, kept). Jarvan IV's Dragon
    /// Strike reads 298 at rank 5 and its Effect1 is 70/115/160/205/250: 118 at rank 1, where the old guess (30% + 70% x rank/5) gave
    /// 131. With no such amount, the largest amount that grows with the rank scales it (amount here / amount at the top); else -1.
    /// Checked on the 210 damaging spells of 1.0.0.132 read here: 183 have a base amount.
    /// </summary>
    internal static double RankDamage(double damageAtTop, int rank, int top, Func<int, int, double> amount)
    {
        if (damageAtTop <= 0.0 || rank <= 0) return -1.0;
        rank = Math.Min(rank, top);
        int best = 0, grows = 0;
        double bestGap = double.MaxValue, growsTop = 0.0;
        for (var n = 1; n <= 6; n++)
        {
            var atTop = amount(n, top);
            if (atTop <= 0.0) continue;
            var ratio = atTop / damageAtTop;
            if (ratio is >= 0.5 and <= 1.05 && Math.Abs(1.0 - ratio) < bestGap) { best = n; bestGap = Math.Abs(1.0 - ratio); }
            if (amount(n, 1) < atTop && atTop > growsTop) { grows = n; growsTop = atTop; }
        }
        if (best != 0) return Math.Max(0.0, damageAtTop - amount(best, top) + amount(best, rank));
        if (grows != 0) return damageAtTop * Math.Max(0.0, amount(grows, rank)) / growsTop;
        return -1.0;
    }

    private int LaneOfSideStructure(Entity unit)
    {
        var name = unit.Name ?? "";
        if (GameMaps.IsTreeline(Map))
        {
            var routed = _waves is not null && MapDefinitions.Lanes.Contains("L") && MapDefinitions.Lanes.Contains("R");
            TurretTier? tier = MapDefinitions.TurretTiers.TryGetValue(name, out var known) ? known : null;
            return LaneOnTreeline(unit.Kind, tier, unit.Position,
                routed ? _waves!.LaneRoute(Team.Order, "L").ToList() : [], routed ? _waves!.LaneRoute(Team.Order, "R").ToList() : []) ?? LaneOfStructure(unit);
        }
        if (name.Contains("_C", StringComparison.Ordinal)) return -1;
        return LaneOfStructure(unit);
    }

    /// <summary>
    /// A Twisted Treeline structure's lane. Amber Classic (owner, 18 December 2026: "on the Twisted Treeline the bots mix up TOP and BOT when
    /// they call 2 enemies here"): the lane route it stands on (0 for L, 2 for R, the routes the waves walk), not its map name's letter.
    /// 1.0.0.150 (22 December 2026): the base, -1, is the nexus, its turret and the fountain. Order's inhibitor turrets are named C_06 and
    /// C_07 there (Chaos's L_01 and R_01), so by the name's C they counted as the base's, while each nexus had a lane. Null without routes.
    /// </summary>
    internal static int? LaneOnTreeline(EntityKind kind, TurretTier? tier, Position2 at, List<Position2> left, List<Position2> right)
    {
        if (kind == EntityKind.Nexus || tier is TurretTier.Nexus or TurretTier.Fountain) return -1;
        if (left.Count < 2 || right.Count < 2) return null;
        double Gap(List<Position2> route) => MinimalBrain.Distance(at, TeamMind.PointAt(route, TeamMind.Along(route, at)));
        return Gap(left) <= Gap(right) ? 0 : 2;
    }

    /// <summary>
    /// Sundial's usual junglers (content/bots/summoner-spells.toml's <c>junglers</c>) that the 1.0.0.132 roster has: the first preference
    /// when a team of five bots and people chooses its jungler (server.bot.utility.sr-jungler).
    /// </summary>
    private static readonly HashSet<string> UsualJunglers = new(StringComparer.OrdinalIgnoreCase)
    {
        "Amumu", "Chogath", "DrMundo", "Evelynn", "Fiddlesticks", "Jax", "JarvanIV", "Kayle", "LeeSin", "Malphite", "Maokai", "MasterYi",
        "Nasus", "Nautilus", "Nocturne", "Nunu", "Olaf", "Rammus", "Rengar", "Shaco", "Shyvana", "Skarner", "Trundle", "Udyr",
        "Volibear", "Warwick", "XinZhao", "Hecarim", "Sejuani", "Mordekaiser", "Pantheon",
    };

    /// <summary>
    /// NOT SUNDIAL (Amber Classic, owner, 17 December 2026: "Twitch struggles too much"): champions a bot only jungles when its team has no
    /// other bot. Twitch (Sundial lists him as a usual jungler) is the one seen struggling; others are added when a game shows it.
    /// </summary>
    private static readonly HashSet<string> NeverJunglers = new(StringComparer.OrdinalIgnoreCase)
    {
        "Twitch",
    };

    /// <summary>
    /// The team's bot jungler (Sundial server.bot.utility.sr-roles, sr-jungler), as an index into <paramref name="bots"/>, or -1: only a
    /// team of five on Summoner's Rift whose people bring no Smite. A usual jungler first, then a fighter or tank, then the last bot.
    /// </summary>
    public static int ChooseJungler(IReadOnlyList<string> bots, int people, bool peopleSmite, IReadOnlyList<bool>? botSmite = null,
        bool twistedTreeline = false)
    {
        // Amber Classic (owner, 17 December 2026): on the Twisted Treeline a team of three or more whose people bring no Smite has one too.
        if (bots.Count == 0 || (twistedTreeline ? bots.Count + people < 3 : bots.Count + people != 5) || peopleSmite) return -1;
        // The bot the platform gave Smite (PlatformGames.Launch) is the jungler.
        if (botSmite is not null)
            for (var i = 0; i < bots.Count && i < botSmite.Count; i++) if (botSmite[i]) return i;
        // Owner, 17 December 2026: a marksman or a support never jungles (nor NeverJunglers); without anyone else, no jungler.
        bool Allowed(int i) => !NeverJunglers.Contains(bots[i]) && BrainBuilds.ClassOf(bots[i]) is not (ChampionClass.Marksman or ChampionClass.Support);
        for (var i = 0; i < bots.Count; i++) if (Allowed(i) && UsualJunglers.Contains(bots[i])) return i;
        for (var i = 0; i < bots.Count; i++)
            if (Allowed(i) && BrainBuilds.ClassOf(bots[i]) is ChampionClass.Fighter or ChampionClass.Tank) return i;
        // A mage before a marksman or a support (the platform ranks its Smite the same way: PlatformGames.JunglerSmite).
        for (var i = 0; i < bots.Count; i++)
            if (Allowed(i) && BrainBuilds.ClassOf(bots[i]) == ChampionClass.Mage) return i;
        for (var i = bots.Count - 1; i >= 0; i--) if (Allowed(i)) return i;
        return -1;
    }

    /// <summary>
    /// The bots' lanes on a two-lane map (Sundial server.bot.utility.tt-policy): the team's seats, people first, take top, bottom,
    /// bottom, then alternate (0 L, 2 R).
    /// </summary>
    public static int[] AssignTwoLanes(int people, int bots)
    {
        int[] pattern = [0, 2, 2, 0, 2, 0];
        return Enumerable.Range(people, bots).Select(index => pattern[index % pattern.Length]).ToArray();
    }

    // Amber Classic (owner, 18 December 2026: "Flash down" calls): an enemy's Flash going on cooldown while its team sees it is known to
    // that team for the cooldown; one it used out of sight is not.
    private readonly Dictionary<(Team Viewer, uint Enemy), (double Cooldown, double Until, double Seen)> _flashes = new();

    /// <summary>The slot's script CanCast; a script that fails here leaves the gate open (the server's own gate still answers).</summary>
    private bool GateOpen(Entity hero, int slot)
    {
        try { return _spells.ScriptCastGateOpen(hero, slot); }
        catch (Exception) { return true; }
    }

    private double FlashSeen(Team viewer, Entity enemy, double now)
    {
        var slot = -1;
        for (var k = 0; k < enemy.SummonerSpells.Count && k < enemy.SummonerCooldowns.Count; k++)
            if (SummonerLoadout.TryCanonicalFromDisplay(enemy.SummonerSpells[k]) == "SummonerFlash") slot = k;
        if (slot < 0) return 0.0;
        var key = (viewer, enemy.NetId);
        var cooldown = enemy.SummonerCooldowns[slot];
        // Seen a moment ago with its Flash (nearly) ready, on a long cooldown now: it flashed in sight. A first sighting, or one after a
        // gap, only records the cooldown.
        if (_flashes.TryGetValue(key, out var known) && now - known.Seen <= 1.0 && cooldown > known.Cooldown + 30.0) known.Until = now + cooldown;
        known.Cooldown = cooldown;
        known.Seen = now;
        _flashes[key] = known;
        return Math.Max(0.0, known.Until - now);
    }

    private static string? LaneName(int lane) => lane switch { 0 => "L", 1 => "C", 2 => "R", _ => null };

    internal sealed class Seat(SessionParticipant participant, IBrain brain, int laneId)
    {
        public SessionParticipant Participant { get; } = participant;
        public IBrain Brain { get; } = brain;
        public int LaneId { get; } = laneId;
        public double NextDecision { get; set; }
        /// <summary>Its place among its team's brain seats (the Crystal Scar's first or second point).</summary>
        public int TeamIndex { get; init; }
        /// <summary>The seat jungles (Sundial's BotRole::jungle).</summary>
        public bool Jungler { get; init; }
        public List<BrainActionResult> Results { get; } = new();
        public BrainSeatStats Stats { get; } = new();
        /// <summary>Its spells as of its last decision, shown to its teammates (UnitView.Kit).</summary>
        public SpellView[]? Kit { get; set; }
        /// <summary>The Crystal Scar point it switched to from a guarded one, kept 8 s.</summary>
        public (uint Id, double Until)? PointHold { get; set; }
        // Amber Classic (bots-memory.json): alive at its last decision, its last place, and whether a death there would have been avoidable.
        public bool WasAlive { get; set; } = true;
        public Position2 LastPlace { get; set; }
        public bool Avoidable { get; set; }
    }
}

/// <summary>Diagnostics of one brain seat: decisions, acts sent and refused by kind, and seconds spent per task.</summary>
public sealed class BrainSeatStats
{
    public int Decisions { get; internal set; }
    public int[] Acts { get; } = new int[Enum.GetValues<BrainActionKind>().Length];
    public int[] Refused { get; } = new int[Enum.GetValues<BrainActionKind>().Length];
    /// <summary>Refused champion spells by slot and the server's reason (CanCast checked again at once).</summary>
    public SortedDictionary<string, int> RefusedWhy { get; } = new(StringComparer.Ordinal);
    /// <summary>Amber Classic: accepted champion spells by slot, name and what they were cast at ("Q SyndraQ at ground").</summary>
    public SortedDictionary<string, int> CastAt { get; } = new(StringComparer.Ordinal);
    public SortedDictionary<string, double> TaskSeconds { get; } = new(StringComparer.Ordinal);

    /// <summary>Seconds alive, and alive standing with no attack away from its fountain (BotController's idle rule).</summary>
    public double AliveSeconds { get; private set; }
    public double IdleSeconds { get; private set; }
    /// <summary>Seconds going home or healing there: the retreat, recall and heal tasks.</summary>
    public double RetreatSeconds => TaskSeconds.GetValueOrDefault("retreat") + TaskSeconds.GetValueOrDefault("recall") +
        TaskSeconds.GetValueOrDefault("heal");

    private double _lastSample = double.NaN;

    // NOT SUNDIAL (Amber Classic): fights and deaths for the report.
    public int[] Casts { get; } = new int[4];
    /// <summary>Its learned spells the effects table knows (combos, heals, shields).</summary>
    public SortedSet<string> Effects { get; } = new(StringComparer.Ordinal);
    /// <summary>
    /// Amber Classic (17 December 2026: Anivia stood in the enemy jungle at 17 minutes "not knowing what to do", and nothing told what she
    /// was deciding): its task changes, the last 400, with where it stood and its health.
    /// </summary>
    public List<BrainStep> Steps { get; } = new();
    private string? _tracedTask;

    internal void Trace(double now, string task, Core.Entity hero)
    {
        if (task == _tracedTask) return;
        _tracedTask = task;
        Steps.Add(new BrainStep(Math.Round(now, 1), task, Math.Round(hero.Position.X), Math.Round(hero.Position.Z),
            Math.Round(hero.MaxHealth > 0 ? hero.Health / hero.MaxHealth : 0, 2)));
        if (Steps.Count > 400) Steps.RemoveAt(0);
    }
    internal void Note(double now, string text, Core.Entity hero)
    {
        Steps.Add(new BrainStep(Math.Round(now, 1), text, Math.Round(hero.Position.X), Math.Round(hero.Position.Z),
            Math.Round(hero.MaxHealth > 0 ? hero.Health / hero.MaxHealth : 0, 2)));
        if (Steps.Count > 400) Steps.RemoveAt(0);
    }
    public int[] Summoners { get; } = new int[2];
    public List<BrainDeath> Deaths { get; } = new();
    public List<BrainFight> Fights { get; } = new();
    private BrainDeath? _lastSeen;
    private bool _wasAlive = true;
    private string _lastTask = "";
    private BrainFight? _open;
    private int _openDead;
    private const double FightWindow = 10.0;

    /// <summary>After a decision: the seat's surroundings, its death if it just died, and the fights it starts and how they end.</summary>
    internal void Watch(Observation o, string task, bool alive)
    {
        var me = o.Self.Unit;
        if (_open is not null && (o.Time - _open.Time > FightWindow || !alive))
        {
            _open.Outcome = !alive ? "died" : o.EnemiesDead > _openDead ? "kill" : "none";
            _open = null;
        }
        else if (_open is not null && o.EnemiesDead > _openDead)
        {
            _open.Outcome = "kill";
            _open = null;
        }
        if (_wasAlive && !alive && _lastSeen is not null) Deaths.Add(_lastSeen with { Time = Math.Round(o.Time, 1) });
        _wasAlive = alive;
        if (!alive) { _lastTask = task; return; }
        var enemies = o.Enemies.Count(e => !e.Dead && MinimalBrain.Distance(e.Position, me.Position) < 1200.0);
        var allies = o.Allies.Count(a => !a.Dead && MinimalBrain.Distance(a.Position, me.Position) < 1200.0);
        var turret = o.Structures.Any(s => s.Kind == UnitKind.Turret && s.Team != me.Team && !s.Dead &&
            MinimalBrain.Distance(s.Position, me.Position) < s.AttackRange + s.Radius + me.Radius);
        _lastSeen = new BrainDeath(0, task, Math.Round(me.HealthFraction, 2), enemies, allies, turret,
            (int)me.Position.X, (int)me.Position.Z);
        if (task == "allin" && _lastTask != "allin" && _open is null)
        {
            _open = new BrainFight(Math.Round(o.Time, 1), enemies, allies + 1, Math.Round(me.HealthFraction, 2));
            _openDead = o.EnemiesDead;
            Fights.Add(_open);
        }
        _lastTask = task;
    }

    internal BrainSeatRow Row(SessionParticipant seat, int lane, bool jungler, string profile) => new(
        seat.ChampionName, seat.Team.ToString(), lane, jungler, profile, seat.SummonerSpell1, seat.SummonerSpell2,
        Decisions, Math.Round(AliveSeconds), Math.Round(IdleSeconds),
        TaskSeconds.ToDictionary(p => p.Key, p => Math.Round(p.Value, 1)),
        Casts.ToArray(), Summoners.ToArray(), Acts.Sum(), Refused.Sum(), Deaths.ToList(), Fights.ToList(), Effects.ToList(), Steps.ToList(),
        LaneMinions, NeutralMinions, MissedNear, MissedByTask.ToDictionary(p => p.Key, p => p.Value), Shots,
        RefusedWhy.ToDictionary(p => p.Key, p => p.Value)) { CastAt = CastAt.ToDictionary(p => p.Key, p => p.Value) };

    /// <summary>Amber Classic: shots that would have hit it, side steps sent, shots taken (estimate); set from the brain at each decision.</summary>
    public BrainShots? Shots { get; set; }

    // Amber Classic (owner, 17 December 2026: the bots "miss their last hits"): its creep score, and the enemy lane minions that died
    // within its attack range + 300 that it did not take (an estimate: a minion taken by an ally there counts as missed too).
    public int LaneMinions { get; private set; }
    public int NeutralMinions { get; private set; }
    public int MissedNear { get; private set; }
    private readonly HashSet<uint> _near = new();
    private int _lastLane = -1;

    /// <summary>The missed minions by what it was doing when they died (and "hero-near" when an enemy hero stood within 1000).</summary>
    public Dictionary<string, int> MissedByTask { get; } = new();

    internal void WatchFarm(Observation o, Core.Entity hero, string task)
    {
        LaneMinions = hero.LaneMinionsKilled;
        NeutralMinions = hero.NeutralMinionsKilled;
        var taken = _lastLane < 0 ? 0 : Math.Max(0, hero.LaneMinionsKilled - _lastLane);
        _lastLane = hero.LaneMinionsKilled;
        var me = o.Self.Unit;
        var alive = new HashSet<uint>();
        var near = new HashSet<uint>();
        foreach (var m in o.Minions)
        {
            if (m.Team == me.Team || m.Lane < 0 || m.Dead) continue;
            alive.Add(m.Id);
            if (!me.Dead && MinimalBrain.Distance(m.Position, me.Position) <= me.AttackRange + me.Radius + m.Radius + 300.0) near.Add(m.Id);
        }
        var died = _near.Count(id => !alive.Contains(id));
        var missed = Math.Max(0, died - taken);
        MissedNear += missed;
        if (missed > 0)
        {
            var why = o.Enemies.Any(e => !e.Dead && MinimalBrain.Distance(e.Position, me.Position) < 1000.0) ? task + "/hero-near" : task;
            MissedByTask[why] = MissedByTask.GetValueOrDefault(why) + missed;
        }
        _near.Clear();
        _near.UnionWith(near);
    }

    internal void Count(string task, double seconds) =>
        TaskSeconds[task] = TaskSeconds.GetValueOrDefault(task) + seconds;

    internal void Sample(Entity hero, double now)
    {
        var elapsed = double.IsNaN(_lastSample) ? 0.0 : now - _lastSample;
        _lastSample = now;
        if (!hero.Alive) return;
        AliveSeconds += elapsed;
        var fountain = MapDefinitions.TeamSpawn(hero.Team);
        var atFountain = MinimalBrain.Distance(hero.Position, fountain) <= CombatService.FountainHealRadius;
        var moving = hero.Waypoints.Count > 0 &&
                (hero.Waypoints.Count > 1 || MinimalBrain.Distance(hero.Position, hero.Waypoints[0]) > 3.0) ||
            hero.Target is Position2 target && MinimalBrain.Distance(hero.Position, target) > 3.0;
        if (!moving && hero.AttackTarget is null && !atFountain) IdleSeconds += elapsed;
    }
}

/// <summary>NOT SUNDIAL (Amber Classic): the brains' report, written beside the session log as bots-report.json.</summary>
public sealed record BrainReport(int Map, double Time, bool Final, string Tuning, IReadOnlyList<BrainSeatRow> Seats,
    IReadOnlyList<BrainPersonRow>? People = null)
{
    /// <summary>Amber Classic: every hero's place every 2 s (the last 30 minutes), for the operator's review.</summary>
    public IReadOnlyList<BrainPositions>? Positions { get; init; }

    /// <summary>1.0.0.150 (owner, 23 December 2026): what each team set out to do together, and what came of it (<see cref="TeamMind.PlansSoFar"/>).</summary>
    public IReadOnlyList<BrainPlanRow>? Plans { get; init; }

    /// <summary>1.0.0.150: the simulation's finished match in numbers, to learn from (<see cref="MatchTrace"/>).</summary>
    public MatchTraceRows? Trace { get; init; }

    /// <summary>1.0.0.150 (owner, 24 December 2026): the teams' decisions, each with what else could be had, to learn from (<see cref="TeamMind.ChoicesSoFar"/>).</summary>
    public TeamChoiceRows? Choices { get; init; }

    /// <summary>1.0.0.150 (owner, 23 December 2026): whether the bots knew or did anything a person could not (<see cref="FairPlay"/>).</summary>
    public IReadOnlyDictionary<string, BrainFairRow>? Fair { get; init; }

    /// <summary>1.0.0.150: every camp, health relics included: how often it came up, how often it was taken, how long it stood untaken.</summary>
    public IReadOnlyList<BrainCampRow>? Camps { get; init; }
}

/// <summary>One camp's game (see <see cref="BrainReport.Camps"/>): its number, its monsters, its spot and its respawn delay.</summary>
public sealed record BrainCampRow(int Camp, string Monsters, double X, double Z, double RespawnDelay, int Spawned, int Taken, double UpSeconds);

/// <summary>The heroes at one moment: "Champion|Team|x|z|health %" (or "dead").</summary>
public sealed record BrainPositions(double Time, IReadOnlyList<string> Heroes)
{
    /// <summary>1.0.0.150, the Crystal Scar only: the five points' owners in the guardians' order (O, C, or n for neutral), then both nexuses:
    /// "OOnCC 480/455".</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Points { get; init; }
}

/// <summary>A person's creep score, beside the bots' (Amber Classic: to compare the bots' farm with the players').</summary>
public sealed record BrainPersonRow(string Name, string Champion, string Team, int LaneMinions, int NeutralMinions);

public sealed record BrainSeatRow(string Champion, string Team, int Lane, bool Jungler, string Profile, string Spell1, string Spell2,
    int Decisions, double AliveSeconds, double IdleSeconds, IReadOnlyDictionary<string, double> TaskSeconds, int[] Casts, int[] Summoners,
    int Acts, int Refused, IReadOnlyList<BrainDeath> Deaths, IReadOnlyList<BrainFight> Fights, IReadOnlyList<string> Effects,
    IReadOnlyList<BrainStep> Steps, int LaneMinions = 0, int NeutralMinions = 0, int MissedNear = 0,
    IReadOnlyDictionary<string, int>? MissedByTask = null, BrainShots? Shots = null, IReadOnlyDictionary<string, int>? RefusedWhy = null)
{
    /// <summary>1.0.0.150: how it liked to play this match (<see cref="BotStyle"/>).</summary>
    public string? Style { get; init; }

    /// <summary>Amber Classic: accepted champion spells by slot, name and what they were cast at (owner, 20 December 2026).</summary>
    public IReadOnlyDictionary<string, int>? CastAt { get; init; }

    /// <summary>Amber Classic: what it used from bots-memory.json and what this game added to it (owner, 18 December 2026).</summary>
    public IReadOnlyDictionary<string, string>? Learned { get; init; }
}

/// <summary>Skillshots against a bot: would have hit it, side steps sent, taken (estimate).</summary>
public sealed record BrainShots(int Threatening, int Dodged, int Taken);

/// <summary>A change of task: when, the new task, where it stood and its health fraction.</summary>
public sealed record BrainStep(double Time, string Task, double X, double Z, double Health);

/// <summary>A death: when, what it was doing, its health and the heroes within 1200 a tenth of a second before, under an enemy turret.</summary>
public sealed record BrainDeath(double Time, string Task, double Health, int Enemies, int Allies, bool UnderTurret, int X, int Z);

/// <summary>An all-in it started: the sides within 1200 and its health then; how it ended within ten seconds (kill, died, none).</summary>
public sealed record BrainFight(double Time, int Enemies, int Side, double Health)
{
    public string Outcome { get; set; } = "open";
}

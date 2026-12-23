using System.Globalization;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Sessions;
using Amberline.Simulation;
using Amberline.Simulation.Bots.Brains;
using Amberline.Simulation.Maps.TowerDefense;
using Amberline.Simulation.Maps.TowerDefense.Hero;
using Amberline.Simulation.Maps.TowerDefense.Rules;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Tools.Diagnostics;

/// <summary>
/// Personal project, tower defense: what each champion deals to the same files of enemies, alone, at three points of a game. Two champions
/// a run, one per lane; each stands on its lane, attacks what passes and casts whatever is ready, through the session's own gate.
/// <c>match td-champions --out dir --pair Lux,Garen [--seconds 45]</c> prints one "td-champion" line per champion and stage.
/// <c>--waves 3,12,25</c> plays those waves of a normal game instead, and prints the part of each wave's health the champion took.
/// </summary>
internal sealed class TowerDefenseChampions : ITowerDefenseModule
{
    /// <summary>Level, finished items held, enemy health and resistances: early, middle and end of a game.</summary>
    private static readonly (int Level, int Items, double Health, double Resist)[] Stages = [(6, 0, 700, 20), (11, 1, 1800, 30), (18, 3, 4500, 45)];
    private const double PostAt = 2600, Reach = 700, Settle = 12;

    private readonly double _seconds;
    private readonly List<Post> _posts = [];
    private ITowerDefenseGame _game = null!;
    private MatchRuntime? _runtime;
    private int _stage = -1;
    private double _stageAt, _next, _act;
    private bool _arrived;

    private readonly int[] _waves;
    private readonly Queue<TdPlannedSpawn> _planned = [];
    private double _waveHealth;

    private TowerDefenseChampions(double seconds, int[] waves) => (_seconds, _waves) = (seconds, waves);

    private int StageCount => _waves.Length > 0 ? _waves.Length : Stages.Length;

    private sealed class Post(int lane, SessionParticipant seat, Position2 at)
    {
        public int Lane { get; } = lane;
        public SessionParticipant Seat { get; } = seat;
        public Position2 At { get; } = at;
        public double Damage;
        public int Kills;
        public int[] Casts = new int[4], Refused = new int[4];
        public double[] TriedAt = new double[4];
        public double? ReleaseAt;
        public HashSet<uint> Hit = [];
        /// <summary>Why the slot was last left alone.</summary>
        public string[] Why = ["", "", "", ""];
    }

    public bool Done { get; private set; }

    public static int RunCli(string[] args)
    {
        string? output = null;
        string[] pair = [];
        var seconds = 45.0;
        int[] waves = [];
        for (var index = 1; index + 1 < args.Length; index += 2)
            switch (args[index])
            {
                case "--out": output = args[index + 1]; break;
                case "--pair": pair = args[index + 1].Split(','); break;
                case "--seconds": seconds = double.Parse(args[index + 1], CultureInfo.InvariantCulture); break;
                case "--waves": waves = args[index + 1].Split(',').Select(int.Parse).ToArray(); break;
                default: Console.Error.WriteLine($"unknown option {args[index]}"); return 1;
            }
        if (output is null || pair.Length != 2) { Console.Error.WriteLine("usage: match td-champions --out dir --pair A,B [--seconds 45]"); return 1; }
        Environment.SetEnvironmentVariable("AMBERLINE_TD", "1");
        var bench = new TowerDefenseChampions(seconds, waves);
        TowerDefenseSetup.Extra = () => bench;
        string[] fillers = ["Soraka", "Taric", "Janna"];
        var report = HeadlessMatch.Run(new HeadlessMatchOptions(7, output, 15, [.. pair, fillers.First(name => !pair.Contains(name)), "Ashe", "Garen", "Annie"])
        {
            MapId = GameMaps.Tutorial, GameMode = GameMaps.ClassicMode,
            OnStep = bench.Bind, StopWhen = () => bench.Done,
        });
        if (report.Outcome != "stopped") Console.WriteLine($"td-champions {string.Join(',', pair)} outcome={report.Outcome}");
        return report.ExitCode;
    }

    private void Bind(MatchRuntime runtime)
    {
        if (_runtime is not null) return;
        _runtime = runtime;
        foreach (var seat in runtime.Session.Participants) runtime.Bots?.SetSeatScripted(seat.PlayerId, true);
    }

    public void Start(ITowerDefenseGame game)
    {
        _game = game;
        for (var lane = 0; lane < 2; lane++) _posts.Add(new Post(lane, _runtime!.Session.Participants[lane], game.Map.Lanes[lane].At(PostAt)));
        // The amount of the event is before the overkill is cut; the health is still the one before the hit.
        game.EnemyDamaged += (enemy, source, amount, _) =>
        {
            if (_posts.Find(post => ReferenceEquals(post.Seat.Hero, source)) is not { } post || !Measuring) return;
            post.Damage += Math.Min(amount, enemy.Unit.Health);
            post.Hit.Add(enemy.Unit.NetId);
        };
        // The other seats would fight ours: they stay dead.
        game.Engine.Combat.FixedRespawnSeconds = 1e6;
        foreach (var other in game.Engine.World.Heroes().Where(hero => _posts.All(post => !ReferenceEquals(post.Seat.Hero, hero))).ToArray()) game.Engine.Combat.Kill(other);
        var died = game.Engine.Combat.UnitDied;
        game.Engine.Combat.UnitDied = (unit, killer) =>
        {
            died?.Invoke(unit, killer);
            if (_posts.Any(post => ReferenceEquals(post.Seat.Hero, unit)))
                Console.WriteLine($"td-died {unit.ChampionName} at={game.Now:0.0} stage={_stage} by={killer?.Name}/{killer?.ChampionName}/{killer?.UnitType}");
        };
        game.EnemyKilled += (_, killer) =>
        {
            if (Measuring && _posts.Find(post => ReferenceEquals(post.Seat.Hero, killer)) is { } post) post.Kills++;
        };
    }

    private bool Measuring => _arrived && _stage < StageCount && (_waves.Length > 0 || _game.Now >= _stageAt + Settle);

    public void Tick(double now)
    {
        if (Done) return;
        // The first stage waits for both to have walked to their lane.
        if (!_arrived)
        {
            if (now >= _act)
            {
                _act = now + 1.0;
                foreach (var post in _posts) Dispatch(post, Encode(post.Seat.Hero!, new BrainAction { Kind = BrainActionKind.Move, Point = post.At }));
            }
            if (now < 90 && _posts.Any(post => Away(post.Seat.Hero!.Position, post.At) > 300)) return;
            _arrived = true;
            NextStage();
        }
        while (_planned.TryPeek(out var planned) && now >= _stageAt + planned.At)
        {
            _planned.Dequeue();
            foreach (var post in _posts)
                _game.Spawn(new TowerDefenseSpawn(planned.Kind.Id, "Red_Minion_Basic", post.Lane, planned.Health, planned.Kind.Speed) { Armor = planned.Kind.Armor, MagicResist = planned.Kind.MagicResist });
        }
        if (_waves.Length == 0 && now >= _next)
        {
            _next = now + 0.6;
            var stage = Stages[_stage];
            foreach (var post in _posts)
                _game.Spawn(new TowerDefenseSpawn("bench", "Red_Minion_Basic", post.Lane, stage.Health, 325) { Armor = stage.Resist, MagicResist = stage.Resist });
        }
        if (now >= _act)
        {
            _act = now + 0.1;
            foreach (var post in _posts) Act(post, now);
        }
        if (_waves.Length > 0 ? _planned.Count > 0 || _game.Enemies.Count > 0 : now < _stageAt + Settle + _seconds) return;
        foreach (var post in _posts)
        {
            var hero = post.Seat.Hero!;
            if (_waves.Length > 0)
            {
                Console.WriteLine(FormattableString.Invariant($"td-share {hero.ChampionName} wave={_waves[_stage]} level={hero.Level} share={post.Damage / _waveHealth:0.000} health={_waveHealth:0} seconds={now - _stageAt:0} casts={string.Join('/', post.Casts)}"));
                continue;
            }
            Console.WriteLine(FormattableString.Invariant($"td-champion {hero.ChampionName} stage={_stage} level={hero.Level} dps={post.Damage / _seconds:0.0} hit={post.Hit.Count} kills={post.Kills} casts={string.Join('/', post.Casts)} refused={string.Join('/', post.Refused)} mana={(hero.MaxMana > 0 ? hero.Mana / hero.MaxMana : 1):0.00} ad={hero.AttackDamage:0} ap={hero.AbilityPower:0} range={hero.AttackRange:0} ranks={string.Join("", hero.SpellRanks)} items={string.Join('+', hero.Inventory.Where(i => i is not null).Select(i => i!.ItemId))}"));
            for (var slot = 0; slot < 4; slot++)
                if (hero.SpellRanks[slot] > 0 && (post.Casts[slot] == 0 || post.Refused[slot] > 10))
                    Console.WriteLine($"td-unused {hero.ChampionName} stage={_stage} slot={slot} casts={post.Casts[slot]} refused={post.Refused[slot]} cooldown={hero.SpellCooldowns[slot]:0.0} sealed={hero.SpellSeals.IsSealed(false, slot)} {post.Why[slot]}");
        }
        NextStage();
    }

    private void NextStage()
    {
        foreach (var enemy in _game.Enemies.ToList()) _game.Engine.Combat.Kill(enemy.Unit);
        if (++_stage >= StageCount) { Done = true; return; }
        (_stageAt, _next) = (_game.Now, _game.Now);
        var stage = _waves.Length > 0 ? default : Stages[_stage];
        if (_waves.Length > 0)
        {
            var wave = _waves[_stage];
            var level = HeroBalance.LevelAfter(wave - 1);
            stage = (level, level >= 18 ? 3 : level >= 11 ? 1 : 0, 0, 0);
            _game.RaiseWaveStarted(wave);
            foreach (var spawn in TdWaves.Plan(wave, TdDifficulty.Normal, 1).OrderBy(spawn => spawn.At)) _planned.Enqueue(spawn);
            _waveHealth = _planned.Sum(spawn => spawn.Health);
        }
        foreach (var post in _posts)
        {
            var hero = post.Seat.Hero!;
            // Small steps: the map's own experience table decides the level.
            _runtime!.Combat.ExperienceHeld = false;
            while (hero.Level < stage.Level && hero.Alive) _runtime!.Combat.AwardHeroProgress(hero, experience: 60);
            RankUp(post, hero);
            Equip(hero, stage.Items);
            hero.Mana = hero.MaxMana;
            hero.Health = hero.MaxHealth;
            (post.Damage, post.Kills, post.ReleaseAt) = (0, 0, null);
            Array.Clear(post.Refused);
            hero.SpellCooldowns[3] = 0.0;
            for (var slot = 0; slot < 4; slot++) post.Why[slot] = "";
            Array.Clear(post.Casts);
            post.Hit.Clear();
        }
    }

    /// <summary>The ultimate first, then the slots by what the scripts say they deal.</summary>
    private void RankUp(Post post, Entity hero)
    {
        var order = Enumerable.Range(0, 3).OrderByDescending(slot => SpellKnowledge.Of(_runtime!.Spells.SpellDataOf(hero, slot).Name).Damage).Prepend(3).ToArray();
        // One point in each first, as a player does.
        foreach (var slot in order.Skip(1)) if (hero.SpellRanks[slot] == 0) Upgrade(post, hero, slot);
        for (var tries = 0; hero.SkillPoints > 0 && tries < 30; tries++)
            foreach (var slot in order) if (_runtime!.Spells.CanRankUp(hero, slot).Allowed && Upgrade(post, hero, slot)) break;
    }

    private bool Upgrade(Post post, Entity hero, int slot) => Dispatch(post, [0x3E, .. BitConverter.GetBytes(hero.NetId), (byte)slot]);

    /// <summary>The bots' own build for the champion, finished items only.</summary>
    private void Equip(Entity hero, int count)
    {
        var shop = new CatalogShop(new ItemCatalog(GameData.Default.Paths), hero, GameData.Default.Paths, "CLASSIC", 1);
        var build = BrainBuilds.Build(BrainBuilds.ClassOf(hero.ChampionName), shop).Where(item => !BrainBuilds.IsStarter(item, shop)).Take(count);
        foreach (var item in build)
            if (hero.Inventory.All(held => held?.ItemId != item) && _runtime!.Spells.GrantItem?.Invoke(hero, item) is { } refused)
                Console.WriteLine($"td-item {hero.ChampionName} {item} {refused}");
    }

    private bool Dispatch(Post post, byte[] payload) =>
        _runtime!.Session.DispatchSeatGameplay(post.Seat, payload, _runtime.Dependencies.Gameplay, _ => true);

    private void Act(Post post, double now)
    {
        if (post.Seat.Hero is not { Alive: true } hero) return;
        if (post.ReleaseAt is { } release)
        {
            if (now < release) return;
            post.ReleaseAt = null;
            if (Target(post, hero, 1500) is { } aim) Dispatch(post, Encode(hero, new BrainAction { Kind = BrainActionKind.Release, Slot = 0, Point = aim.Position }));
            return;
        }
        // An order during the cast would end the channel that follows it.
        if (hero.CastWindupRemaining > 0.0 || hero.PendingCast is not null || hero.ActiveScriptChannels > 0 || hero.CastChannelEndsIn is > 0.0 || hero.ForcedMove is not null) return;
        if (Away(hero.Position, post.At) > Reach)
        {
            Dispatch(post, Encode(hero, new BrainAction { Kind = BrainActionKind.Move, Point = post.At }));
            return;
        }
        if (Target(post, hero, Math.Max(Reach, hero.AttackRange)) is not { } target) return;
        for (var slot = 3; slot >= 0; slot--)
        {
            if (hero.SpellRanks[slot] <= 0 || hero.SpellCooldowns[slot] > 0.0 || now < post.TriedAt[slot] + 0.5) continue;
            // The ultimate waits for the measure: its cooldown is longer than that.
            if (slot == 3 && !Measuring || hero.SpellSeals.IsSealed(false, slot)) continue;
            var costs = _runtime!.Spells.SpellDataOf(hero, slot).ManaCosts;
            if (hero.MaxMana > 0 && costs.Count > 0 && hero.Mana < costs[Math.Min(hero.SpellRanks[slot], costs.Count) - 1]) continue;
            if (Cast(post, hero, slot, target, now)) return;
        }
        if (hero.AttackTarget != target.NetId) Dispatch(post, Encode(hero, new BrainAction { Kind = BrainActionKind.Attack, Point = target.Position, Target = target.NetId }));
    }

    private bool Cast(Post post, Entity hero, int slot, Entity target, double now)
    {
        var spell = _runtime!.Spells.SpellDataOf(hero, slot);
        var targeting = hero.SpellTargetingOverrides.TryGetValue(slot, out var other) ? other : BbChampionModule.RawCount(spell, "SpellData*TargettingType");
        var range = spell.CastRangeAt(hero.SpellRanks[slot]);
        var flags = (long)BbSpellTargeting.Flags(spell);
        // A toggle already on is left on; a change of shape is left out, the bench plays the first one.
        if (_runtime.Buffs is null || Toggled(hero, slot) || spell.Name is "EliseR" or "JayceStanceHtG" or "JayceStanceGtH" or "AspectOfTheCougar") return false;
        // Nor is a second press that only ends what the first began.
        if (Undoes.Any(end => spell.Name.EndsWith(end, StringComparison.OrdinalIgnoreCase)) ||
            Running.Contains(spell.Name) && hero.Buffs.Any(buff => buff.Name.Equals(spell.Name, StringComparison.OrdinalIgnoreCase))) return false;
        var enemies = (flags & 0x400) != 0;
        var self = targeting is 0 or 4;
        post.Why[slot] = $"{spell.Name} targeting={targeting} flags={flags:X} range={range:0} radius={spell.CastRadius:0} away={Away(hero.Position, target.Position):0}";
        if (self && !(enemies && range >= 10000) && Away(hero.Position, target.Position) > 350) return false;
        if (!self && enemies && range is > 0 and < 20000 && Away(hero.Position, target.Position) > range + spell.CastRadius) return false;
        var point = self || targeting == 1 && !enemies ? hero.Position : target.Position;
        var end = targeting == 8 ? Along(target.Position, _game.Map.Lanes[post.Lane], _game.EnemyOf(target)?.Progress ?? 0) : point;
        post.TriedAt[slot] = now;
        if (!Dispatch(post, Encode(hero, new BrainAction { Kind = BrainActionKind.Cast, Slot = slot, Point = point, End = end, Target = targeting is 1 or 5 ? enemies ? target.NetId : hero.NetId : 0 })))
        {
            if (Measuring) post.Refused[slot]++;
            return false;
        }
        if (Measuring) post.Casts[slot]++;
        if (spell.Name == "VarusQ") post.ReleaseAt = now + 1.5;
        return true;
    }

    private static readonly string[] Undoes = ["BladestormLeave", "Cancel", "SlideReturn", "SlideReturnM", "LocusOfPowerToggle"];
    private static readonly HashSet<string> Running = new(StringComparer.OrdinalIgnoreCase) { "GlacialStorm", "JarvanIVCataclysm", "PowerBall" };

    private bool Toggled(Entity hero, int slot) => _runtime!.Dependencies.HeroStatsHooks.IsSpellToggledOn(hero, slot);

    private static Position2 Along(Position2 from, TowerDefenseLane lane, double progress) => lane.At(Math.Max(0, progress - 400));

    /// <summary>The weakest enemy within reach of the post, then the nearest: a player finishes what is hurt, and does not run down the lane after one.</summary>
    private Entity? Target(Post post, Entity hero, double reach) => _game.Enemies
        .Where(enemy => enemy.Spawn.Lane == post.Lane && enemy.Unit.Alive && Away(enemy.Unit.Position, post.At) < reach)
        .OrderBy(enemy => enemy.Unit.Health).ThenBy(enemy => Away(enemy.Unit.Position, hero.Position)).FirstOrDefault()?.Unit;

    private byte[] Encode(Entity hero, BrainAction act) => BrainPackets.Encode(hero.NetId, act, point => _runtime!.Navigation.HeightAt(point))!;

    private static double Away(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
}

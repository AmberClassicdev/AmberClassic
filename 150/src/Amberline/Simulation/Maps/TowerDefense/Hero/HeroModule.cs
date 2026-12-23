using Amberline.Core;

namespace Amberline.Simulation.Maps.TowerDefense.Hero;

/// <summary>The players' champions: their level, how hard they hit, their shop and the augments they choose in the card panel.</summary>
internal sealed class HeroModule : ITowerDefenseModule
{
    private readonly Dictionary<uint, HeroState> _heroes = [];
    private readonly Random _random = new();
    private ITowerDefenseGame _game = null!;
    private HeroItems _items = null!;
    private bool _balanced = true;
    private int _wave = 1;
    private double _nextStrike;

    /// <summary>The number of waves of the game, which sets how fast the champion levels.</summary>
    public Func<int> Waves { get; init; } = () => 40;

    /// <summary>Whose tower it is, for the augments that strengthen a player's own towers; null counts it for every player.</summary>
    public Func<Entity, TowerDefensePlayer?>? TowerOwner { get; set; }

    public void Start(ITowerDefenseGame game)
    {
        _game = game;
        var engine = game.Engine;
        _items = new HeroItems(engine);
        // AMBERLINE_TD_BALANCE=0 is for measuring the champions as they are.
        _balanced = Environment.GetEnvironmentVariable("AMBERLINE_TD_BALANCE") != "0";
        foreach (var player in game.Players) _heroes[player.Champion.NetId] = new HeroState(game, player, _items, _random, this);

        engine.Combat.ExperienceHeld = true;
        engine.Combat.FixedRespawnSeconds = HeroBalance.RespawnSeconds;
        engine.Combat.DamageScale = Scale;
        engine.Shop.OpenEverywhere = true;
        engine.Shop.Bought += (hero, spent) => StateOf(hero)?.OnBought(spent);
        engine.Spells.ChampionCast += (hero, slot) => StateOf(hero)?.OnCast(slot);
        var dealt = engine.Combat.DamageDealt;
        engine.Combat.DamageDealt = (source, target, amount, kind, time) => { dealt?.Invoke(source, target, amount, kind, time); OnDealt(source, target, amount, kind); };
        engine.PanelHeard += Hear;
        game.EnemyKilled += (enemy, killer) => { if (killer is not null) StateOf(Owner(killer))?.OnKill(enemy); };
        game.WaveStarted += wave => { _wave = wave; foreach (var hero in _heroes.Values) hero.OnWaveStarted(); };
        game.WaveEnded += wave =>
        {
            foreach (var hero in _heroes.Values)
            {
                hero.OnWaveEnded();
                hero.RaiseTo(HeroBalance.LevelAfter(wave, Waves()));
                if (AugmentDraft.TierAfter(wave) is { } tier) hero.Offer(wave, tier);
            }
        };
        foreach (var hero in _heroes.Values) hero.RaiseTo(HeroBalance.StartingLevel);
    }

    public void Tick(double now)
    {
        foreach (var hero in _heroes.Values) hero.Tick();
        if (now < _nextStrike) return;
        _nextStrike = now + HeroBalance.StrikeEvery;
        foreach (var enemy in _game.Enemies.Where(enemy => HeroBalance.Strike(enemy.Spawn.Kind, 1) > 0.0).ToArray()) StrikeBack(enemy);
    }

    /// <summary>A boss, or an enemy that shoots, hits the nearest champion in reach without stopping its walk.</summary>
    private void StrikeBack(TowerDefenseEnemy enemy)
    {
        if (enemy.Unit.Alive && _game.Players.Select(player => player.Champion).Where(hero => hero.Alive && HeroState.Near(hero, enemy.Unit, HeroBalance.StrikeRange))
                .MinBy(hero => Math.Abs(hero.Position.X - enemy.Unit.Position.X) + Math.Abs(hero.Position.Z - enemy.Unit.Position.Z)) is { } target)
            _game.Engine.Combat.ApplyHit(enemy.Unit.NetId, target.NetId, HeroBalance.Strike(enemy.Spawn.Kind, target.Level), DamageType.Physical, DamageSourceKind.Raw);
    }

    private HeroState? StateOf(Entity unit) => _heroes.GetValueOrDefault(unit.NetId);
    private Entity Owner(Entity unit) => unit.OwnerNetId != 0 ? _game.Engine.World.Get(unit.OwnerNetId) ?? unit : unit;

    private double Scale(Entity? source, Entity target, double amount, DamageType type, DamageSourceKind? kind)
    {
        if (source is null || amount <= 0.0 || _game.EnemyOf(target) is not { } enemy) return amount;
        var owner = Owner(source);
        if (StateOf(owner) is { } hero)
            return amount * (_balanced ? HeroBalance.Coefficient(owner.ChampionName, owner.Level, _wave) : 1.0) * hero.DamageFactor(enemy, kind);
        if (!_game.Towers.Contains(owner)) return amount;
        var master = TowerOwner?.Invoke(owner);
        foreach (var state in _heroes.Values)
            if (master is null || ReferenceEquals(state.Player, master)) amount *= state.TowerFactor(owner, enemy);
        return amount;
    }

    private void OnDealt(Entity source, Entity target, double amount, DamageSourceKind kind)
    {
        if (_game.EnemyOf(target) is { } enemy) StateOf(Owner(source))?.OnDealt(enemy, amount, kind);
    }

    /// <summary>"!td augment id" gives one at once, for trying them in the demonstration game only.</summary>
    private bool Hear(Entity champion, string line)
    {
        if (!DemoModule.Enabled || StateOf(champion) is not { } hero) return false;
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        switch (words)
        {
            case ["!td", "augment", var id] when AugmentCatalog.All.FirstOrDefault(augment => augment.Id == id) is { } augment:
                hero.Take(augment);
                return true;
            case ["!td", "wave", var number] when int.TryParse(number, out var wave):
                _game.RaiseWaveEnded(wave);
                _game.RaiseWaveStarted(wave + 1);
                return true;
            case ["!td", "bar"]:
                _game.ShowStatus(hero.Player, new PanelStatus("Vague 3 / 40", "75 vies", "Prochaine vague dans", 28, "Lancer"));
                return true;
            default: return false;
        }
    }
}

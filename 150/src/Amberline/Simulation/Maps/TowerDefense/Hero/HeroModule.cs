using Amberline.Core;

namespace Amberline.Simulation.Maps.TowerDefense.Hero;

/// <summary>The players' units: their shop and the augments they choose in the card panel.</summary>
internal sealed class HeroModule : ITowerDefenseModule
{
    private readonly Dictionary<uint, HeroState> _heroes = [];
    private readonly Random _random = new();
    private ITowerDefenseGame _game = null!;
    private HeroItems _items = null!;

    /// <summary>Whose tower it is, for the augments that strengthen a player's own towers; null counts it for every player.</summary>
    public Func<Entity, TowerDefensePlayer?>? TowerOwner { get; set; }

    public void Start(ITowerDefenseGame game)
    {
        _game = game;
        var engine = game.Engine;
        _items = new HeroItems(engine);
        foreach (var player in game.Players) _heroes[player.Champion.NetId] = new HeroState(game, player, _items, _random, this);

        // A plain unit has no levels.
        engine.Combat.ExperienceHeld = true;
        engine.Combat.DamageScale = Scale;
        engine.Shop.OpenEverywhere = true;
        engine.Shop.Bought += (hero, spent) => StateOf(hero)?.OnBought(spent);
        engine.Spells.ChampionCast += (hero, slot) => StateOf(hero)?.OnCast(slot);
        var dealt = engine.Combat.DamageDealt;
        engine.Combat.DamageDealt = (source, target, amount, kind, time) => { dealt?.Invoke(source, target, amount, kind, time); OnDealt(source, target, amount, kind); };
        engine.PanelHeard += Hear;
        engine.Input += (_, packet) => PlayerUnit.IsSummonerCast(packet);
        game.EnemyKilled += (enemy, killer) => { if (killer is not null) StateOf(Owner(killer))?.OnKill(enemy); };
        game.WaveStarted += _ => { foreach (var hero in _heroes.Values) hero.OnWaveStarted(); };
        game.WaveEnded += wave =>
        {
            foreach (var hero in _heroes.Values)
            {
                hero.OnWaveEnded();
                if (AugmentDraft.TierAfter(wave) is { } tier) hero.Offer(wave, tier);
            }
        };
    }

    public void Tick(double now)
    {
        foreach (var hero in _heroes.Values) hero.Tick();
    }

    private HeroState? StateOf(Entity unit) => _heroes.GetValueOrDefault(unit.NetId);
    private Entity Owner(Entity unit) => unit.OwnerNetId != 0 ? _game.Engine.World.Get(unit.OwnerNetId) ?? unit : unit;

    private double Scale(Entity? source, Entity target, double amount, DamageType type, DamageSourceKind? kind)
    {
        if (source is null || amount <= 0.0 || _game.EnemyOf(target) is not { } enemy) return amount;
        var owner = Owner(source);
        if (StateOf(owner) is { } hero)
            return amount * hero.DamageFactor(enemy, kind);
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

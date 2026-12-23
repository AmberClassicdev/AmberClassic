using Amberline.Core;

namespace Amberline.Simulation.Maps.TowerDefense.Hero;

/// <summary>One player's champion: the augments it holds and what they do.</summary>
internal sealed class HeroState(ITowerDefenseGame game, TowerDefensePlayer player, HeroItems items, Random random, HeroModule module)
{
    private const int Ultimate = 3;
    /// <summary>Hits of one spell on several enemies land within this many seconds.</summary>
    private const double SameSpell = 0.25;
    private const double SplashRadius = 250.0, CommandRadius = 900.0, MarkSeconds = 3.0;

    private readonly HashSet<string> _taken = [];
    private readonly HashSet<uint> _areaTargets = [];
    private readonly Dictionary<uint, double> _marked = [];
    private readonly List<(TowerDefenseEnemy Center, double Amount)> _splashes = [];
    private readonly HashSet<TowerDefenseEnemy> _weak = [];
    private double _areaSince = double.NegativeInfinity, _ultimateLeft;
    private double _frenzy;
    private int _redraws = AugmentDraft.Redraws;
    // Asks on its own account: an unanswered choice of item must not give way to the next augment.
    private readonly object _smith = new();
    private bool _bladeReady, _plain;

    public TowerDefensePlayer Player { get; } = player;
    private Entity Hero => Player.Champion;
    private TowerDefenseEngine Engine => game.Engine;

    public bool Has(string id) => _taken.Contains(id);

    // Choosing.

    public void Offer(int wave, AugmentTier tier, IReadOnlyCollection<string>? replaced = null)
    {
        var cards = AugmentDraft.Draw(tier, _taken, Fits, random, replaced);
        if (cards.Count == 0) return;
        game.Ask(Player, this, $"Vague {wave} terminée : choisis un augment", cards.Select(card => card.Card).ToList(), slot =>
        {
            if (slot < cards.Count) { Take(cards[slot]); return; }
            _redraws--;
            Offer(wave, tier, cards.Select(card => card.Id).ToList());
        }, _redraws > 0 ? "Nouveau tirage (1 par partie)" : null);
    }

    private bool Fits(Augment augment) => augment.For switch
    {
        AugmentFor.ManaUsers => Engine.Stats.UsesMana(Hero),
        // A form change or a toggle in the ultimate's place gains nothing from half its cooldown.
        AugmentFor.LongUltimate => Engine.Data.Spell(Engine.Spells.ChampionSpellName(Hero, Ultimate), 3).Cooldowns[0] >= 30.0,
        _ => true,
    };

    public void Take(Augment augment)
    {
        if (!_taken.Add(augment.Id)) return;
        Engine.Log?.Write("GAMEPLAY", "INFO", "td.augment", new Dictionary<string, object?> { ["id"] = augment.Id, ["champion"] = Hero.ChampionName });
        switch (augment.Id)
        {
            case "mana-spring": Raise("PercentMPRegenMod", 1.0); break;
            case "clear-mind":
                for (var slot = 0; slot < 4; slot++) Hero.SpellParCostMultipliers[slot] = -0.4;
                Push();
                break;
            case "bottomless": Raise("PercentMPPoolMod", 0.4); break;
            case "quick-hands":
                Raise("PercentAttackSpeedMod", 0.2);
                Raise("PercentCooldownMod", -0.1);
                break;
            case "long-sight": Raise("FlatAttackRangeMod", 125.0); break;
            case "light-feet": Raise("FlatMovementSpeedMod", 60.0); break;
            case "precision": Raise("FlatCritChanceMod", 0.25); break;
            case "supply": if (items.Component(Hero) is { } part) items.Give(game, Player, part); break;
            case "old-chest": if (Pick(1) is [var found]) items.Give(game, Player, found); break;
            case "master-smith":
                if (Pick(3) is { Count: > 0 } three)
                    game.Ask(Player, _smith, "Maître forgeron : choisis un objet", three.Select(items.Card).ToList(), slot => items.Give(game, Player, three[slot]));
                break;
        }
    }

    private IReadOnlyList<int> Pick(int count)
    {
        var all = items.Finished(Hero).ToArray();
        random.Shuffle(all);
        return all.Take(count).ToList();
    }

    // Statistics.

    /// <summary>Adds to a permanent modifier, the ones items and scripts feed (HeroStatCalculator).</summary>
    private void Raise(string modifier, double amount)
    {
        Hero.PermanentStatMods[modifier] = Hero.PermanentStatMods.GetValueOrDefault(modifier) + amount;
        Engine.Stats.Refresh(Hero);
        Push();
    }

    private void Push() => Engine.Spells.SendChampionStats(Hero);

    private void AddMana(double amount)
    {
        if (!Engine.Stats.UsesMana(Hero)) return;
        Hero.Mana = Math.Min(Hero.MaxMana, Hero.Mana + amount);
        Push();
    }

    public void RaiseTo(int level)
    {
        Engine.Combat.ExperienceHeld = false;
        while (Hero.Level < level)
            Engine.Combat.AwardHeroProgress(Hero, experience: Math.Max(1.0, Engine.Combat.ExperienceThreshold(Hero.Level + 1) - Hero.Experience),
                allowExperienceWhileDead: true);
        Engine.Combat.ExperienceHeld = true;
    }

    // Damage.

    /// <summary>What a hit of this champion is multiplied by, its own balance aside.</summary>
    public double DamageFactor(TowerDefenseEnemy enemy, DamageSourceKind? kind)
    {
        if (_plain) return 1.0;
        var bonus = 0.0;
        if (Has("sharp")) bonus += 0.15;
        if (Has("overload")) bonus += 0.40;
        if (Has("one-army")) bonus += Math.Min(0.40, 0.02 * game.Towers.Count(tower => module.TowerOwner?.Invoke(tower) is not { } owner || ReferenceEquals(owner, Player)));
        if (Has("giant-slayer") && IsLarge(enemy)) bonus += 0.35;
        var factor = 1.0 + bonus;
        if (kind == DamageSourceKind.Basic)
        {
            if (_bladeReady) factor *= 2.0;
            _bladeReady = false;
        }
        else if (kind is DamageSourceKind.Spell or DamageSourceKind.SpellAoe or DamageSourceKind.SpellPersist)
        {
            factor *= HeroBalance.AreaShare(AreaTarget(enemy.Unit.NetId));
            if (Has("precision") && random.NextDouble() < Hero.CritChance) factor *= Hero.CritMultiplier;
        }
        return factor;
    }

    /// <summary>Which target of the running spell this enemy is, from one.</summary>
    private int AreaTarget(uint unit)
    {
        if (game.Now - _areaSince > SameSpell)
        {
            _areaSince = game.Now;
            _areaTargets.Clear();
        }
        _areaTargets.Add(unit);
        return _areaTargets.Count;
    }

    /// <summary>What a hit of a tower is multiplied by for this player's augments.</summary>
    public double TowerFactor(Entity tower, TowerDefenseEnemy enemy)
    {
        var factor = 1.0;
        if (_marked.TryGetValue(enemy.Unit.NetId, out var until) && until >= game.Now) factor *= 1.10;
        if (Has("commander") && Near(tower, Hero, CommandRadius)) factor *= 1.20;
        if (Has("one-army")) factor *= 1.0 + 0.05 * _taken.Count;
        return factor;
    }

    public void OnDealt(TowerDefenseEnemy enemy, double amount, DamageSourceKind kind)
    {
        if (_plain) return;
        if (Has("marked")) _marked[enemy.Unit.NetId] = game.Now + MarkSeconds;
        if (Has("splash") && kind == DamageSourceKind.Basic) _splashes.Add((enemy, amount * 0.4));
        if (Has("executioner") && !IsBoss(enemy)) _weak.Add(enemy);
    }

    public void OnCast(int slot) => _bladeReady |= Has("spellblade") && slot is >= 0 and < 4;

    public void OnKill(TowerDefenseEnemy enemy)
    {
        _marked.Remove(enemy.Unit.NetId);
        if (Has("mana-harvest")) AddMana(Hero.MaxMana * 0.03);
        if (Has("bounty") && enemy.Spawn.Bounty > 0.0) game.Give(Player, enemy.Spawn.Bounty * 0.2, enemy.Unit);
        if (Has("frenzy") && _frenzy < 0.60 - 1e-9)
        {
            _frenzy += 0.03;
            Raise("PercentAttackSpeedMod", 0.03);
        }
    }

    public void OnBought(double spent)
    {
        if (Has("friendly-shop") && spent > 0.0) game.Give(Player, Math.Floor(spent * 0.2));
    }

    public void OnWaveStarted()
    {
        if (Has("bottomless")) AddMana(Hero.MaxMana);
    }

    public void OnWaveEnded()
    {
        if (_frenzy > 0.0) Raise("PercentAttackSpeedMod", -_frenzy);
        _frenzy = 0.0;
        _marked.Clear();
    }

    /// <summary>The hits that come from other hits wait for the end of the step, when those have landed.</summary>
    public void Tick()
    {
        if (Has("grand-finale")) HalveUltimate();
        if (_splashes.Count == 0 && _weak.Count == 0) return;
        _plain = true;
        foreach (var (center, amount) in _splashes.ToArray())
            foreach (var enemy in game.Enemies.Where(enemy => !ReferenceEquals(enemy, center) && Near(enemy.Unit, center.Unit, SplashRadius)).ToArray())
            {
                Strike(enemy, amount);
                if (Has("executioner") && !IsBoss(enemy)) _weak.Add(enemy);
            }
        foreach (var enemy in _weak.ToArray())
            if (enemy.Unit.Alive && enemy.Unit.Health < enemy.Unit.MaxHealth * 0.10) Strike(enemy, enemy.Unit.Health + 1.0);
        _plain = false;
        _splashes.Clear();
        _weak.Clear();
    }

    private void Strike(TowerDefenseEnemy enemy, double amount) =>
        Engine.Combat.ApplyHit(Hero.NetId, enemy.Unit.NetId, amount, DamageType.True, DamageSourceKind.Proc);

    /// <summary>A cooldown that has just gone up is the ultimate's new one.</summary>
    private void HalveUltimate()
    {
        var left = Hero.SpellCooldowns.Count > Ultimate ? Hero.SpellCooldowns[Ultimate] : 0.0;
        if (left > _ultimateLeft + 0.05)
        {
            left *= 0.5;
            Hero.SpellCooldowns[Ultimate] = left;
            Engine.Spells.Effects.SendCooldown(Hero, Ultimate, left);
        }
        _ultimateLeft = left;
    }

    /// <summary>The rules name every boss "boss…"; an enemy that costs more than a life is a large one.</summary>
    private static bool IsBoss(TowerDefenseEnemy enemy) => enemy.Spawn.Kind.StartsWith("boss", StringComparison.OrdinalIgnoreCase);
    private static bool IsLarge(TowerDefenseEnemy enemy) => IsBoss(enemy) || enemy.Spawn.Lives > 1;

    internal static bool Near(Entity a, Entity b, double radius)
    {
        var delta = a.Position - b.Position;
        return delta.X * delta.X + delta.Z * delta.Z <= radius * radius;
    }
}

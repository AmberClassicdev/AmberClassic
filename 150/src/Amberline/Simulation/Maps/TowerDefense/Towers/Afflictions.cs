using Amberline.Core;
using Amberline.Core.Buffs;

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

/// <summary>
/// What the towers put on the enemies: slows, burns, stuns, broken armour, weakness. The strongest of each sort counts, they do not add up.
/// </summary>
/// <param name="shocked">A slow and a burn of two towers met on an enemy (<see cref="Reactions"/>): the burn's tower.</param>
internal sealed class Afflictions(ITowerDefenseGame game, Action<Tower, TowerDefenseEnemy, double> burnDamage, Action<Tower, TowerDefenseEnemy> shocked)
{
    /// <summary>How long broken armour and weakness stay after a hit.</summary>
    public const double WoundTime = 4.0;
    /// <summary>A stunned enemy cannot be stunned again before this many times the stun's length.</summary>
    public const double StunRest = 1.5;
    /// <summary>What a stun or a slow has left on a boss.</summary>
    public const double BossResistance = 0.35;
    public const double SlowestSpeed = 0.25;
    private const double BurnBeat = 0.5;

    private sealed class State
    {
        public (double Amount, double Until) Slow, Shred, Weaken;
        public Tower? SlowFrom, StunFrom;
        public (double PerSecond, double Until, Tower? From) Burn;
        public double NextBurn, StunUntil, StunRestUntil, ShockRestUntil, ShownSlow, ShownShred;
        public (double Armor, double SpellBlock) Resistances;
    }

    private readonly Dictionary<TowerDefenseEnemy, State> _states = [];

    public static bool IsBoss(TowerDefenseEnemy enemy) => enemy.Spawn.Kind.Contains("boss", StringComparison.OrdinalIgnoreCase);

    public void Forget(TowerDefenseEnemy enemy) => _states.Remove(enemy);

    public double Weakness(TowerDefenseEnemy enemy) =>
        _states.TryGetValue(enemy, out var state) && game.Now < state.Weaken.Until ? state.Weaken.Amount : 0.0;

    /// <summary>The tower whose stun holds the enemy now, if any.</summary>
    public Tower? StunnedBy(TowerDefenseEnemy enemy) =>
        _states.TryGetValue(enemy, out var state) && game.Now < state.StunUntil ? state.StunFrom : null;

    public void Slow(Tower from, TowerDefenseEnemy enemy, double amount, double seconds)
    {
        var state = Of(enemy);
        var (held, now) = (game.Now < state.Slow.Until ? state.Slow.Amount : 0.0, Resisted(enemy, amount));
        if (now > held) state.SlowFrom = from.Root;
        state.Slow = Stronger(state.Slow, now, seconds);
    }

    public void Shred(TowerDefenseEnemy enemy, double amount, double seconds) => Of(enemy).Shred = Stronger(Of(enemy).Shred, amount, seconds);
    public void Weaken(TowerDefenseEnemy enemy, double amount, double seconds) => Of(enemy).Weaken = Stronger(Of(enemy).Weaken, amount, seconds);

    public void Burn(Tower from, TowerDefenseEnemy enemy, double perSecond, double seconds)
    {
        var state = Of(enemy);
        var burning = game.Now < state.Burn.Until;
        if (burning && state.Burn.PerSecond > perSecond) return;
        if (!burning) state.NextBurn = game.Now + BurnBeat;
        state.Burn = (perSecond, game.Now + seconds, from);
    }

    public bool Stun(Tower from, TowerDefenseEnemy enemy, double seconds)
    {
        var state = Of(enemy);
        if (game.Now < state.StunRestUntil || !enemy.Unit.Alive) return false;
        seconds = Resisted(enemy, seconds);
        (state.StunFrom, state.StunUntil) = (from.Root, game.Now + seconds);
        state.StunRestUntil = game.Now + seconds * (1.0 + StunRest);
        game.Engine.Spells.Buffs.Add(enemy.Unit, "Stun", BuffType.Stun, seconds, from.Unit.NetId);
        return true;
    }

    public void Tick()
    {
        foreach (var (enemy, state) in _states.ToArray())
        {
            if (!enemy.Unit.Alive) { _states.Remove(enemy); continue; }
            ShowSpeed(enemy, state, game.Now < state.Slow.Until ? state.Slow.Amount : 0.0);
            ShowResistances(enemy, state, game.Now < state.Shred.Until ? state.Shred.Amount : 0.0);
            if (TdFeatures.Has(TdFeatures.Reactions) && state.Burn.From is { } burner && game.Now < state.Burn.Until
                && Reactions.Shocks(game.Now < state.Slow.Until ? state.SlowFrom : null, burner.Root, game.Now, state.ShockRestUntil))
            {
                state.ShockRestUntil = game.Now + Reactions.ShockRest;
                shocked(burner, enemy);
                burnDamage(burner, enemy, state.Burn.PerSecond * Reactions.ShockSeconds);
                if (!enemy.Unit.Alive) continue;
            }
            if (state.Burn.From is not { } from || game.Now < state.NextBurn) continue;
            if (state.NextBurn > state.Burn.Until + 1e-6) { state.Burn = default; continue; }
            state.NextBurn += BurnBeat;
            burnDamage(from, enemy, state.Burn.PerSecond * BurnBeat);
        }
    }

    private void ShowSpeed(TowerDefenseEnemy enemy, State state, double slow)
    {
        if (slow == state.ShownSlow) return;
        // The unit's own speed is its baseline, so the champions' slows still count on top of it.
        var full = (enemy.Unit.MovementSpeedBaseline ?? enemy.Unit.Speed) / Kept(state.ShownSlow);
        state.ShownSlow = slow;
        enemy.Unit.MovementSpeedBaseline = full * Kept(slow);
        game.Engine.Spells.Buffs.RefreshMovementSpeed(enemy.Unit, push: true);
    }

    private static double Kept(double slow) => Math.Max(SlowestSpeed, 1.0 - slow);

    private static void ShowResistances(TowerDefenseEnemy enemy, State state, double shred)
    {
        if (shred == state.ShownShred) return;
        var unit = enemy.Unit;
        if (state.ShownShred == 0.0) state.Resistances = unit.ResistanceBaseline ?? (unit.Armor, unit.SpellBlock);
        state.ShownShred = shred;
        var kept = Math.Max(0.0, 1.0 - shred);
        // What the champions' own buffs add or take stays as it is.
        var (armor, spellBlock) = unit.ResistanceBaseline ?? (unit.Armor, unit.SpellBlock);
        var (newArmor, newSpellBlock) = (state.Resistances.Armor * kept, state.Resistances.SpellBlock * kept);
        unit.Armor += newArmor - armor;
        unit.SpellBlock += newSpellBlock - spellBlock;
        unit.ResistanceBaseline = (newArmor, newSpellBlock);
    }

    private State Of(TowerDefenseEnemy enemy)
    {
        if (!_states.TryGetValue(enemy, out var state)) _states[enemy] = state = new State();
        return state;
    }

    private (double, double) Stronger((double Amount, double Until) now, double amount, double seconds)
    {
        if (amount <= 0.0) return now;
        var until = game.Now + seconds;
        if (game.Now >= now.Until || amount > now.Amount) return (amount, until);
        return amount == now.Amount ? (amount, Math.Max(until, now.Until)) : now;
    }

    private static double Resisted(TowerDefenseEnemy enemy, double value) =>
        value * enemy.Spawn.ControlTaken * (IsBoss(enemy) ? BossResistance : 1.0);
}

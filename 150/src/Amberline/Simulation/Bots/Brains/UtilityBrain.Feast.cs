// Amber Classic. Cho'Gath's Feast for the utility brain.
using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

public sealed partial class UtilityBrain
{
    private const string FeastSpell = "Feast";
    /// <summary>Feast's stacks stop at six (the server script's BBSpellBuffAdd Feast, MaxStack 6).</summary>
    private const int FeastMaxStacks = 6;
    /// <summary>Feast's damage to a unit that is not a champion (the server script: FeastBase 1000 at every rank).</summary>
    private const double FeastOnUnits = 1000.0;
    /// <summary>No enemy champion seen this close: Feast is not needed for a kill soon, so it may take a stack.</summary>
    private const double FeastQuiet = 1500.0;

    /// <summary>
    /// Owner, 20 December 2026: "Cho'Gath never casts his ultimate (0 times in 3 games out of 3)". Feast was cast only at the fight's
    /// target, when that one was within its 150 reach and the damage killed it; a low champion beside it, a minion or a monster never.
    /// Now (the 1.0.0.132 server script, Feast.luaobj; 300/475/650 in the 150 Feast.inibin's Effect2): true damage, 300/475/650 + 0.7 AP
    /// on a champion, 1000 + 0.7 AP on anything else; a kill gives a stack (six at most), each a bigger and tougher Cho'Gath.
    /// <list type="bullet">
    /// <item>A kill: any visible enemy champion in reach whose health the damage takes (95% of it, a margin for regeneration), the fight's
    /// target first. Also while escaping: a kill ends the chase.</item>
    /// <item>A stack (a choice, no source): below six stacks, no enemy champion seen within 1500, a third of its mana left after the cost,
    /// on the enemy minion or the jungle monster in reach with the most health that the 1000 + 0.7 AP takes. A cannon minion or a big
    /// monster when one is there.</item>
    /// </list>
    /// Null: not Feast.
    /// </summary>
    private bool? Feast(Observation o, SpellView s, int slot, UnitView? focus, List<BrainAction> acts)
    {
        if (slot != Ultimate || !s.Name.Equals(FeastSpell, StringComparison.OrdinalIgnoreCase)) return null;
        var me = o.Self.Unit;
        if (me.Dead || !s.Ready || s.Rank == 0 || o.Time - _slotTried[slot] < 0.5 || o.Time - _slotRefused[slot] < 2.0) return false;
        if (o.Self.UsesMana && me.Mana < s.ManaCost) return false;
        var reach = EffectiveRange(s);
        var ap = s.Coefficient * me.AbilityPower;
        UnitView? victim = null;
        foreach (var e in o.Enemies.OrderBy(e => e.Id == focus?.Id ? 0 : 1))
            if (!e.Dead && e.Kind == UnitKind.Hero && e.Targetable && e.Visible && Distance(e.Position, me.Position) <= reach + e.Radius &&
                s.Amount2 > 0.0 && e.Health <= 0.95 * (s.Amount2 + ap))
            {
                victim = e;
                break;
            }
        if (victim is null && o.Self.FeastStacks < FeastMaxStacks && _option != Option.Retreat &&
            !o.Enemies.Any(e => !e.Dead && e.Kind == UnitKind.Hero && e.Visible && Distance(e.Position, me.Position) < FeastQuiet) &&
            (!o.Self.UsesMana || me.MaxMana <= 0.0 || me.Mana - s.ManaCost >= me.MaxMana / 3.0))
        {
            foreach (var u in o.Minions.Concat(o.Monsters))
                if (!u.Dead && u.Team != me.Team && u.Targetable && u.Visible && Distance(u.Position, me.Position) <= reach + u.Radius &&
                    u.Health <= 0.95 * (FeastOnUnits + ap) && (victim is null || u.Health > victim.Health))
                    victim = u;
        }
        if (victim is null) return false;
        acts.Add(BrainAction.Cast(slot, victim.Position, victim.Id));
        _slotTried[slot] = o.Time;
        Task = $"cast-{slot}";
        return true;
    }
}

// Amber Classic. Rules of the utility brain for champions the 1.0.0.150 client adds (the spells written in 150/scripts).
using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

public sealed partial class UtilityBrain
{
    // --- Syndra's Force of Will (owner, 20 December 2026: no impossible casts, "Syndra's W on bosses or allies") ---

    private const string DarkSphere = "SyndraQ", ForceOfWillGrab = "SyndraW";
    private Position2 _sphereAt;
    private double _sphereTime = -100;

    /// <summary>
    /// Force of Will's first cast takes one of Syndra's own Dark Spheres or an enemy minion near the clicked point, nothing else
    /// (150/scripts/Spells/SyndraW.lua: no ally, no champion, no epic monster; a cast that finds nothing does nothing). The brain grabs
    /// only to throw: with an enemy hero within the spell's range, it clicks the sphere it conjured (alive for Dark Sphere's Effect2
    /// seconds) or the nearest enemy lane minion in range; with neither, it does not cast. The throw (the slot then reads SyndraWCast) is
    /// an ordinary ground spell. Null: not the grab.
    /// </summary>
    private bool? ForceOfWill(Observation o, SpellView s, int slot, UnitView? focus, List<BrainAction> acts)
    {
        if (!s.Name.Equals(ForceOfWillGrab, StringComparison.OrdinalIgnoreCase)) return null;
        if (!s.Ready || s.Rank == 0 || o.Time - _slotTried[slot] < 0.5 || o.Time - _slotRefused[slot] < 2.0) return false;
        var me = o.Self.Unit;
        if (focus is null || focus.Kind != UnitKind.Hero || focus.Dead || Distance(focus.Position, me.Position) > s.Range + focus.Radius)
            return false;
        Position2? grab = null;
        var sphere = o.Self.Spells[0];
        if (sphere.Name.Equals(DarkSphere, StringComparison.OrdinalIgnoreCase) && o.Time - _sphereTime < sphere.Amount2 - 1.0 &&
            Distance(_sphereAt, me.Position) <= s.Range)
            grab = _sphereAt;
        else
        {
            var best = s.Range;
            foreach (var m in o.Minions)
                if (m.Kind == UnitKind.Minion && m.Team != me.Team && !m.Dead && m.Targetable && Distance(m.Position, me.Position) <= best)
                {
                    best = Distance(m.Position, me.Position);
                    grab = m.Position;
                }
        }
        if (grab is null) return false;
        acts.Add(BrainAction.Cast(slot, grab.Value));
        _slotTried[slot] = o.Time;
        Task = $"cast-{slot}";
        return true;
    }

    // --- Varus's Piercing Arrow (a charged spell: the 1.0.0.150 client holds the key, then lets go) ---

    private const string PiercingArrow = "VarusQ";
    /// <summary>How long the brain holds the shot: most of the growth of its range and damage (the script grows them over the data's 1.3 s).</summary>
    private const double ChargeHold = 1.0;
    private Position2 _chargeAim;

    /// <summary>
    /// While Varus holds Piercing Arrow (the VarusQ buff: 150/scripts/Spells/VarusQ.lua), the brain lets go after <see cref="ChargeHold"/>
    /// seconds toward the hero it fights, or where that hero last stood; a shot never let go fails and loses half its mana. Without this
    /// a bot's cast would only ever start the charge. Null: not a charge in progress (the cast that starts it is an ordinary one).
    /// </summary>
    private bool? ChargedShot(Observation o, SpellView s, int slot, UnitView? focus, List<BrainAction> acts)
    {
        if (!s.Name.Equals(PiercingArrow, StringComparison.OrdinalIgnoreCase) || !o.Self.Buffs.Contains(PiercingArrow)) return null;
        if (focus is not null && !focus.Dead) _chargeAim = focus.Position;
        if (o.Time - _slotTried[slot] < ChargeHold) return false;
        var me = o.Self.Unit;
        var aim = Distance(_chargeAim, me.Position) > 1.0 && _chargeAim != default ? _chargeAim : Toward(me.Position, o.EnemyFountain, 500.0);
        acts.Add(BrainAction.Release(slot, aim));
        Task = $"release-{slot}";
        return true;
    }

    /// <summary>Notes where a Dark Sphere was conjured.</summary>
    private void RememberSphere(Observation o, BrainAction a)
    {
        if (a.Slot != 0 || !o.Self.Spells[0].Name.Equals(DarkSphere, StringComparison.OrdinalIgnoreCase)) return;
        _sphereAt = a.Point;
        _sphereTime = o.Time;
    }
}

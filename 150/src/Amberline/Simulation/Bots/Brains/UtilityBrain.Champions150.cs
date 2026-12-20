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

    // --- Kha'Zix's evolutions (1.0.0.150: a point per rank of Void Assault, spent with the client's evolve key) ---

    /// <summary>
    /// The order Kha'Zix evolves in: Enlarged Claws (Q: Taste Their Fear's range and missing-health damage on an isolated target), Spike
    /// Racks (W: three spikes, the slow), Wings (E: Leap's range and its reset on a kill), then Active Camouflage (R). A choice: the 150
    /// files and the notes of the time give no order; Q first is the damage of his main spell from level 6.
    /// </summary>
    private static readonly int[] EvolveOrder = [0, 1, 2, 3];
    private double _evolveRefused = -100, _evolved = -100;

    private void EvolveSpell(Observation o, List<BrainAction> acts)
    {
        if (o.Self.EvolvePoints <= 0 || o.Time - _evolved < 0.5 || o.Time - _evolveRefused < 5.0) return;
        foreach (var slot in EvolveOrder)
        {
            if ((o.Self.EvolveFlags >> slot & 1u) != 0 || o.Self.Spells[slot].Rank == 0) continue;
            acts.Add(BrainAction.Evolve(slot));
            _evolved = o.Time;
            return;
        }
    }

    // --- 1.0.0.150 ultimates the generic rule never cast (owner, 20 December 2026: "Syndra, Lulu, Rengar, Hecarim: little or no ult") ---

    /// <summary>
    /// The ultimates of the champions 1.0.0.150 adds whose use the generic rule cannot read from their data:
    /// Syndra's Unleashed Power (an enemy champion only: three spheres and the Dark Sphere she left within reach, each Effect1 + 0.2 AP
    /// magic damage), Darius's Noxian Guillotine (an enemy champion only: true damage, Effect1 + 0.75 bonus attack damage, 20% more per
    /// Hemorrhage stack), both cast to kill or on a hero of an all-in under half health; Lulu's Wild Growth (an allied champion or herself
    /// only, never an enemy); Hecarim's Onslaught of Shadows (a charge of 300 to 1000 that ends in a fear); Rengar's Thrill of the Hunt
    /// (stealth and speed to reach a hero, or to get away); Kha'Zix's Void Assault (stealth in an all-in, or to get away); Fiora's Blade
    /// Waltz (an enemy champion within 400). Null: not one of them.
    /// </summary>
    private bool? Ultimate150(Observation o, SpellView s, int slot, UnitView? focus, UnitView? monster, UnitView? chaser, bool escaping,
        List<BrainAction> acts)
    {
        if (slot != Ultimate) return null;
        var name = s.Name;
        if (!(name.Equals("SyndraR", StringComparison.OrdinalIgnoreCase) || name.Equals("DariusExecute", StringComparison.OrdinalIgnoreCase) ||
              name.Equals("LuluR", StringComparison.OrdinalIgnoreCase) || name.Equals("HecarimUlt", StringComparison.OrdinalIgnoreCase) ||
              name.Equals("RengarR", StringComparison.OrdinalIgnoreCase) || name.Equals("KhazixR", StringComparison.OrdinalIgnoreCase) ||
              name.Equals("FioraDance", StringComparison.OrdinalIgnoreCase)))
            return null;
        if (!s.Ready || s.Rank == 0 || o.Time - _slotTried[slot] < 0.5 || o.Time - _slotRefused[slot] < 2.0) return false;
        var me = o.Self.Unit;
        var hero = monster is null && focus is { Kind: UnitKind.Hero, Dead: false } ? focus : null;
        BrainAction? act = null;
        switch (name.ToLowerInvariant())
        {
            case "syndrar":
            case "dariusexecute":
                if (escaping) return false;
                // The hero in reach it kills, the focus first; else the all-in's hero under half health.
                var syndra = name.Equals("SyndraR", StringComparison.OrdinalIgnoreCase);
                UnitView? victim = null;
                foreach (var e in o.Enemies.OrderBy(e => e.Id == hero?.Id ? 0 : 1))
                    if (!e.Dead && e.Kind == UnitKind.Hero && e.Targetable && e.Visible &&
                        Distance(e.Position, me.Position) <= EffectiveRange(s) + e.Radius &&
                        e.Health <= 0.95 * (syndra ? UnleashedPower(o, s, e) : Guillotine(o, s, e)))
                    { victim = e; break; }
                if (victim is null && hero is not null && _option == Option.Allin && hero.HealthFraction < 0.5 && hero.Targetable &&
                    Distance(hero.Position, me.Position) <= EffectiveRange(s) + hero.Radius)
                    victim = hero;
                if (victim is not null) act = BrainAction.Cast(slot, victim.Position, victim.Id);
                break;
            case "lulur":
            {
                // On herself or an allied champion in range: below 35% with an enemy champion within 800, or in an all-in with two enemy
                // champions within 350 of it (the knock-up and the slow around the grown ally).
                var range = EffectiveRange(s);
                UnitView? grown = null;
                foreach (var a in o.Allies.Prepend(me))
                {
                    if (a.Dead || a.Kind != UnitKind.Hero || !a.Targetable || Distance(a.Position, me.Position) > range + a.Radius) continue;
                    var near = o.Enemies.Count(e => !e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, a.Position) < 800.0);
                    var packed = o.Enemies.Count(e => !e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, a.Position) < 350.0);
                    if ((a.HealthFraction < 0.35 && near > 0) || (_option == Option.Allin && packed >= 2))
                        if (grown is null || a.HealthFraction < grown.HealthFraction) grown = a;
                }
                if (grown is not null) act = BrainAction.Cast(slot, grown.Position, grown.Id);
                break;
            }
            case "hecarimult":
            {
                if (hero is null || escaping || !hero.Targetable) break;
                var gap = Distance(hero.Position, me.Position);
                // The charge reaches 1000; it goes on the all-in's hero, a hero under the tuning's ultimate share, or two heroes it would scare.
                var two = o.Enemies.Count(e => !e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, hero.Position) < 300.0) >= 2;
                if (gap > HecarimCharge || (UnderEnemyTurret(o, hero.Position, 0.0) && hero.HealthFraction >= 0.3)) break;
                if (_option == Option.Allin || hero.HealthFraction < Tuning.UltBelow || two)
                {
                    var at = Predict(hero, 0.25);
                    act = BrainAction.Cast(slot, Distance(at, me.Position) > HecarimCharge ? Toward(me.Position, at, HecarimCharge) : at);
                }
                break;
            }
            case "fioradance":
            {
                // Blade Waltz (FioraDance.lua): an enemy champion within 400, five strikes, untargetable meanwhile. On the all-in's hero, a hero
                // under the tuning's ultimate share, or two heroes within 400 of her target (the strikes jump between them); not into a turret.
                if (hero is null || escaping || !hero.Targetable || Distance(hero.Position, me.Position) > EffectiveRange(s) + hero.Radius) break;
                if (UnderEnemyTurret(o, hero.Position, 0.0) && hero.HealthFraction >= 0.3) break;
                var pair = o.Enemies.Count(e => !e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, hero.Position) < 400.0) >= 2;
                if (_option == Option.Allin || hero.HealthFraction < Tuning.UltBelow || pair) act = BrainAction.Cast(slot, hero.Position, hero.Id);
                break;
            }
            case "rengarr":
            case "khazixr":
            {
                var rengar = name.Equals("RengarR", StringComparison.OrdinalIgnoreCase);
                if (escaping)
                {
                    if (chaser is not null && me.HealthFraction < 0.35) act = BrainAction.Cast(slot, me.Position, me.Id);
                    break;
                }
                if (hero is null || o.Self.Buffs.Contains(name)) break;
                var gap = Distance(hero.Position, me.Position);
                // Rengar closes on the all-in's hero unseen (or a hurt one within 1500 out of a turret); Kha'Zix vanishes in the fight.
                if (rengar ? (_option == Option.Allin || hero.HealthFraction < 0.4) && gap is > 500.0 and < 1500.0 &&
                             !UnderEnemyTurret(o, hero.Position, 0.0) && me.HealthFraction >= 0.4
                           : _option == Option.Allin && gap < 700.0)
                    act = BrainAction.Cast(slot, me.Position, me.Id);
                break;
            }
        }
        if (act is not BrainAction chosen) return false;
        acts.Add(chosen);
        _slotTried[slot] = o.Time;
        Task = $"cast-{slot}";
        return true;
    }

    /// <summary>Onslaught of Shadows's longest charge (HecarimUlt.lua: 300 to 1000).</summary>
    private const double HecarimCharge = 1000.0;

    /// <summary>Unleashed Power on <paramref name="e"/>: three spheres, and the Dark Sphere she left within 1010 (CastRadius) of her if any.</summary>
    private double UnleashedPower(Observation o, SpellView s, UnitView e)
    {
        var spheres = 3 + (o.Time - _sphereTime < o.Self.Spells[0].Amount2 - 0.5 && Distance(_sphereAt, o.Self.Unit.Position) <= 1010.0 ? 1 : 0);
        return spheres * (s.Amount + s.Coefficient * o.Self.Unit.AbilityPower) * 100.0 / (100.0 + Math.Max(0.0, e.SpellBlock));
    }

    /// <summary>
    /// Noxian Guillotine on <paramref name="e"/> (DariusExecute.lua): true damage, Effect1 + 0.75 bonus attack damage, 20% more (Effect3) per
    /// Hemorrhage stack. The bonus attack damage is his attack damage less Darius's base, 50 + 3.5 a level (the 150 Darius.inibin).
    /// </summary>
    private static double Guillotine(Observation o, SpellView s, UnitView e)
    {
        var me = o.Self.Unit;
        var bonus = Math.Max(0.0, me.AttackDamage - (50.0 + 3.5 * Math.Max(0, me.Level - 1)));
        return (s.Amount + 0.75 * bonus) * (1.0 + 0.2 * Math.Min(5, e.Hemorrhage));
    }

    // --- Jayce's and Elise's forms (1.0.0.150: R swaps the form and the three other spells with it) ---

    /// <summary>The form swaps: the R of the ranged form (Jayce's cannon, Elise's human) and of the melee one (hammer, spider).</summary>
    private const string JayceToHammer = "JayceStanceGtH", JayceToCannon = "JayceStanceHtG", EliseToSpider = "EliseR", EliseToHuman = "EliseRSpider";
    private double _formSwap150 = -100;

    /// <summary>
    /// Amber Classic (owner, 20 December 2026: "proper mechanics, Jayce's and Elise's forms"), after Nidalee's <see cref="CougarForm"/>:
    /// the ranged form pokes and opens; it turns melee to finish in a trade or an all-in once its Q is spent or its hero stands within 350
    /// (Jayce's leap reaches 600, Elise's bite 475), and Elise turns spider to get away (Rappel). The melee form turns back when no enemy
    /// champion is within 1000 (or, in the jungle, no camp is being fought), when its hero stands beyond 700 outside an all-in, or, for
    /// Jayce, to get away (the swap's speed). 3 s at least between swaps unless fleeing. Null: not a form swap.
    /// </summary>
    private bool? Forms150(Observation o, SpellView s, int slot, UnitView? hero, UnitView? chaser, bool escaping, List<BrainAction> acts)
    {
        if (slot != Ultimate) return null;
        var name = s.Name;
        var ranged = name.Equals(JayceToHammer, StringComparison.OrdinalIgnoreCase) || name.Equals(EliseToSpider, StringComparison.OrdinalIgnoreCase);
        var melee = name.Equals(JayceToCannon, StringComparison.OrdinalIgnoreCase) || name.Equals(EliseToHuman, StringComparison.OrdinalIgnoreCase);
        if (!ranged && !melee) return null;
        if (!s.Ready || s.Rank == 0 || o.Time - _slotRefused[slot] < 2.0) return false;
        var me = o.Self.Unit;
        var elise = name.StartsWith("Elise", StringComparison.OrdinalIgnoreCase);
        var running = escaping && chaser is not null;
        if (o.Time - _formSwap150 < (running ? 1.0 : 3.0)) return false;
        var target = hero is { Dead: false } ? hero : null;
        var gap = target is null ? double.MaxValue : Distance(target.Position, me.Position);
        var fighting = _option is Option.Trade or Option.Allin;
        bool swap;
        if (ranged)
        {
            var q = o.Self.Spells[0];
            var spent = !q.Ready || q.Rank == 0;
            var reach = elise ? 475.0 : 600.0;
            swap = (running && elise) ||
                   (!escaping && target is not null && fighting && gap <= reach && (spent || gap <= 350.0) &&
                    !(target.Kind == UnitKind.Hero && UnderEnemyTurret(o, target.Position, 0.0) && me.HealthFraction < 0.5));
        }
        else
        {
            var anyNear = o.Enemies.Any(e => !e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, me.Position) < 1000.0);
            var camp = target is not null && target.Kind != UnitKind.Hero;
            swap = (running && !elise) ||
                   (!running && !camp && (!anyNear || (target is not null && gap > 700.0 && _option != Option.Allin)));
        }
        if (!swap) return false;
        acts.Add(BrainAction.Cast(slot, me.Position, me.Id));
        _formSwap150 = o.Time;
        _slotTried[slot] = o.Time;
        Task = $"cast-{slot}";
        return true;
    }

    // --- Rengar's Ferocity (1.0.0.150: five points in his PAR_OTHER pool, read here as his mana and its maximum) ---

    /// <summary>
    /// Amber Classic (owner, 20 December 2026: "Rengar's Ferocity"): with five Ferocity the next Savagery, Battle Roar or Bola Strike is
    /// empowered and spends them all (CharScriptRengar.lua). The brain spends them on purpose: Battle Roar's heal below half health with an
    /// enemy near (or below 35% anywhere), Bola Strike's root on a hero beyond his reach or walking away, Savagery's hit on a hero (or the
    /// camp's monster) within his reach; otherwise it keeps them. Below five, the spells follow the ordinary rule. Null: not Rengar at five.
    /// </summary>
    private bool? Ferocity(Observation o, SpellView s, int slot, UnitView? focus, UnitView? monster, List<BrainAction> acts)
    {
        if (slot >= Ultimate || !o.Self.Champion.Equals("Rengar", StringComparison.OrdinalIgnoreCase)) return null;
        var me = o.Self.Unit;
        if (me.MaxMana <= 0.0 || me.Mana < me.MaxMana - 0.01) return null;
        if (!s.Ready || s.Rank == 0 || o.Time - _slotTried[slot] < 0.5 || o.Time - _slotRefused[slot] < 2.0) return false;
        var target = monster ?? (focus is { Kind: UnitKind.Hero, Dead: false, Targetable: true } ? focus : null);
        var reach = me.AttackRange + me.Radius + (target?.Radius ?? 0.0) + 50.0;
        var gap = target is null ? double.MaxValue : Distance(target.Position, me.Position);
        var enemyNear = o.Enemies.Any(e => !e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, me.Position) < 900.0);
        var spells = o.Self.Spells;
        bool Can(int i) => spells[i].Ready && spells[i].Rank > 0;
        int? pick = null;
        if (Can(1) && (me.HealthFraction < 0.35 || (me.HealthFraction < 0.5 && enemyNear))) pick = 1;
        else if (target is { Kind: UnitKind.Hero } && Can(2) && gap <= EffectiveRange(spells[2]) + target.Radius &&
                 (gap > reach || (target.Path.Count > 0 && Distance(target.Path[^1], me.Position) > gap))) pick = 2;
        else if (target is not null && Can(0) && gap <= reach) pick = 0;
        if (pick != slot) return false;
        BrainAction act = slot switch
        {
            1 => BrainAction.Cast(slot, me.Position, me.Id),
            2 => BrainAction.Cast(slot, target!.Position, target.Id),
            _ => BrainAction.Cast(slot, me.Position, me.Id),
        };
        acts.Add(act);
        _slotTried[slot] = o.Time;
        Task = $"cast-{slot}";
        return true;
    }

    // --- Draven's Spinning Axes (1.0.0.150: an axe lands 1.2 s after the hit and lies 1.2 s; standing within 100 of it catches it) ---

    private readonly Dictionary<uint, (Position2 Point, double Lands)> _axes = new();

    /// <summary>
    /// Amber Classic (owner, 20 December 2026: "Draven's axes"): Draven walks under the axes he throws (DravenSpinningReturnCatch.lua: within
    /// 100 of the point, from its landing until 1.2 s later) unless he is getting away, the point is under an enemy turret he does not dive,
    /// or the walk would bring him within reach of two enemy champions while under half health. He leaves for it at the last moment (the
    /// walk takes the time left before it lands, with 0.15 s spare) and does not start an attack meanwhile; once there he waits for it.
    /// </summary>
    private bool CatchAxe(Observation o, List<BrainAction> acts)
    {
        foreach (var (missile, point, landsIn) in o.Axes) _axes[missile] = (point, o.Time + landsIn);
        var holding = o.Self.Buffs.Contains("DravenSpinningReturnCatch");
        foreach (var gone in _axes.Where(a => !holding || o.Time > a.Value.Lands + AxeLies).Select(a => a.Key).ToList()) _axes.Remove(gone);
        if (_axes.Count == 0) return false;
        var me = o.Self.Unit;
        if (me.Dead || me.Immobile || o.Self.Casting || o.Self.AttackWindup || _option == Option.Retreat) return false;
        var speed = Math.Max(1.0, me.MoveSpeed);
        foreach (var (key, (point, lands)) in _axes.OrderBy(a => a.Value.Lands))
        {
            var gap = Distance(point, me.Position);
            var walk = Math.Max(0.0, gap - AxeCatch) / speed;
            if (o.Time + walk > lands + AxeLies) { _axes.Remove(key); continue; }
            if (UnderEnemyTurret(o, point, 0.0) && !UnderEnemyTurret(o, me.Position, 0.0)) continue;
            if (me.HealthFraction < 0.5 && o.Enemies.Count(e => !e.Dead && e.Kind == UnitKind.Hero &&
                    Distance(e.Position, point) < e.AttackRange + e.Radius + me.Radius + 100.0) >= 2) continue;
            if (gap <= AxeCatch)
            {
                if (o.Time >= lands) return false; // caught this decision (the buff's next update)
                // Under it before it lands: an attack on a unit in reach still goes out (he does not move for it), nothing else.
                if (o.Time + o.Self.AttackWait < lands - 0.3 && (Enemy(o, _attacking) ?? o.Minions.FirstOrDefault(m => m.Id == _attacking && m.Team != me.Team)) is { Dead: false } swing &&
                    Distance(swing.Position, me.Position) <= me.AttackRange + me.Radius + swing.Radius)
                    return false;
                acts.Add(BrainAction.Stop(me.Position));
                Task = "catch-axe";
                return true;
            }
            if (o.Time + walk + 0.15 < lands) continue;
            acts.Add(BrainAction.Move(Toward(me.Position, point, gap - 25.0)));
            _goal = null;
            Task = "catch-axe";
            return true;
        }
        return false;
    }

    /// <summary>How long an axe lies (DravenSpinningReturnCatch.lua) and how near it Draven stands to catch it (DravenSpinningReturn's CastRadius).</summary>
    private const double AxeLies = 1.2, AxeCatch = 70.0;

    /// <summary>
    /// Amber Classic (owner, 20 December 2026: no impossible casts): self-centred spells of 1.0.0.150 whose data range is not their reach, so
    /// the brain cast them at heroes they could not touch. Hate Spike leaves toward an enemy within EvelynnQ's CastRadius (450; its
    /// CastRange is 10000, EvelynnQ.lua); Rampage strikes the enemies within 350 (HecarimRapidSlash.lua; its CastRadius is 800).
    /// </summary>
    private static readonly Dictionary<string, double> SelfAoeReach = new(StringComparer.OrdinalIgnoreCase)
    {
        ["EvelynnQ"] = 450.0, ["HecarimRapidSlash"] = 350.0,
    };
}

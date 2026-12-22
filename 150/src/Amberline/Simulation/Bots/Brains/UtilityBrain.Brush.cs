using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL (owner, 22 December 2026: "as soon as you step into a brush the bots drop you", "let them throw skillshots into the last brush
/// they saw you in, guessing where you are, without staying stuck in front of it"). A hero gone into a brush, from Sundial's remember_brush
/// and hunt_brush (server.bot.utility.sr-brush): a spell where it should be by now, then in after it when the fight is worth it, or on with
/// the game. Nothing here reads where the hero really is: only where it was last seen, and which way it was walking.
/// </summary>
public sealed partial class UtilityBrain
{
    private const double BrushVanish = 250.0, BrushReach = 100.0, BrushNear = 1200.0;
    /// <summary>
    /// Longest walk after the hero, its share past the way there, how long the brush stays worth a spell (one comes off cooldown meanwhile),
    /// and how far ahead the hero is guessed to have walked.
    /// </summary>
    private const double BrushSearch = 5.0, BrushWait = 1.5, BrushMemory = 4.0, BrushLead = 1.5;
    /// <summary>Two searches of the same brush that found nobody in this many seconds: it does not walk into it again before then.</summary>
    private const double BrushAgain = 15.0;

    private sealed class BrushSearching
    {
        /// <summary>The hero as last seen, when it was missed, and how long it is walked after.</summary>
        public required UnitView Foe;
        public double Since, WalkUntil;
        public int Patch;
        /// <summary>The brush cell nearest to where it was last seen.</summary>
        public Position2 Entry;
        /// <summary>It was in a fight with it, not only near it.</summary>
        public bool Fought;
        public bool Going;
        public int Shots;
    }

    private BrushSearching? _brush;
    private readonly List<(UnitView Foe, bool Fought)> _nearby = new();
    private readonly List<(int Patch, double At)> _brushEmpty = new();
    private double _seenAt = -100;
    private int _seenDead;

    /// <summary>It is going after a hero into a brush: its trips and errands wait for the end of it.</summary>
    private bool GoesIntoBrush => _brush is { Going: true };

    /// <summary>Notes the heroes near it, and starts a search for one no longer seen that was last seen by a brush.</summary>
    private void RememberBrush(Observation o)
    {
        var me = o.Self.Unit;
        if (_brush is { } search && (o.Time >= Math.Max(search.WalkUntil, search.Since + BrushMemory) || Enemy(o, search.Foe.Id) is not null || o.EnemiesDead != _seenDead || me.Dead))
            _brush = null;
        else if (_brush is { Going: true } walked && o.Time >= walked.WalkUntil)
        {
            walked.Going = false;
            _brushEmpty.Add((walked.Patch, o.Time));
        }
        if (Tuning.Brushes && o.Brush.Count > 0 && !me.Dead && o.EnemiesDead == _seenDead && o.Time - _seenAt < 1.0)
        {
            var best = double.MaxValue;
            foreach (var (foe, fought) in _nearby)
            {
                // The one it was fighting before the nearest.
                var rank = Distance(me.Position, foe.Position) + (fought ? 0.0 : BrushNear);
                if (rank >= best || Enemy(o, foe.Id) is not null || _brush is { Fought: true } && !fought) continue;
                if (BrushBy(o, foe.Position) is not { } by) continue;
                best = rank;
                _prey = 0;
                _brush = new BrushSearching
                {
                    Foe = foe, Since = o.Time, Patch = by.Patch, Entry = by.Cell, Fought = fought,
                    WalkUntil = o.Time + Math.Min(BrushSearch, BrushWait + Distance(me.Position, by.Cell) / Math.Max(200.0, me.MoveSpeed)),
                };
            }
            if (best < double.MaxValue && _brush is { } started)
            {
                _brushEmpty.RemoveAll(x => o.Time - x.At > BrushAgain);
                started.Going = EntersBrush(o, started);
            }
        }
        _nearby.Clear();
        _seenAt = o.Time;
        _seenDead = o.EnemiesDead;
        if (me.Dead) return;
        foreach (var e in o.Enemies)
            if (!e.Dead && e.Kind == UnitKind.Hero && e.MaxHealth > 0 && Distance(me.Position, e.Position) <= BrushNear)
                _nearby.Add((e, e.Id == me.AttackTarget || _option is Option.Allin or Option.Trade && e.Id == _focus ||
                    _option != Option.Retreat && _call.Stance == TeamMind.Stance.Engage && e.Id == _call.Focus));
    }

    /// <summary>The brush a point is by: its nearest inner cell, within <see cref="BrushVanish"/>.</summary>
    private static (int Patch, Position2 Cell)? BrushBy(Observation o, Position2 at)
    {
        (int, Position2)? found = null;
        var best = BrushVanish;
        for (var i = 0; i < o.Brush.Count; i++)
            foreach (var cell in o.Brush[i])
            {
                var d = Distance(at, cell);
                if (d < best) (best, found) = (d, (i, cell));
            }
        return found;
    }

    /// <summary>Whether the brush is worth walking into: the fight that waits there, with whoever may be hidden with the hero, is one it wins.</summary>
    private bool EntersBrush(Observation o, BrushSearching search)
    {
        var me = o.Self.Unit;
        var foe = search.Foe;
        if (_option == Option.Retreat || me.HealthFraction < 0.3 || Distance(me.Position, search.Entry) > BrushNear + 100.0 ||
            UnderEnemyTurret(o, search.Entry, TurretMargin)) return false;
        if (_brushEmpty.Count(x => x.Patch == search.Patch) >= 2) return false;
        // The nexus falls first (MindFight).
        if (Minded(o) && _errand is { Kind: TeamMind.Errand.Press, Why: "end" } && Distance(_errand.At, me.Position) < 1800.0) return false;
        var edge = BrushEdge(o, search);
        // Its point on the Crystal Scar comes first, but for a hero close by that it was beating.
        if (OffErrand(o, search.Entry) && !(search.Fought && Distance(me.Position, search.Entry) < 900.0 && (foe.HealthFraction < HuntHealth || edge >= 0.5))) return false;
        if (search.Fought)
            return edge >= (search.Going ? Tuning.TeamKeep : 0.5 * Tuning.TeamEngage) - (foe.HealthFraction < 0.35 ? 0.15 : 0.0);
        // A hero it was not fighting is looked for only from strength, as Sundial's bots do.
        var friends = o.Allies.Count(a => !a.Dead && a.HealthFraction >= 0.5 && Distance(a.Position, me.Position) <= BrushNear && Distance(a.Position, search.Entry) <= BrushNear);
        var foes = o.Enemies.Count(e => !e.Dead && Distance(e.Position, search.Entry) <= BrushNear);
        return edge > 0.0 && me.HealthFraction >= 0.6 && me.Level >= foe.Level && friends > foes;
    }

    /// <summary>How the fight in the brush should end (TeamMind.Judge), as its difficulty reads it.</summary>
    private double BrushEdge(Observation o, BrushSearching search)
    {
        var me = o.Self.Unit;
        double Arrives(UnitView u) => Math.Clamp((Distance(u.Position, search.Entry) - Math.Max(u.AttackRange, 300.0)) / Math.Max(200.0, u.MoveSpeed), 0.0, 4.0);
        List<TeamMind.Fighter> ours = [TeamMind.Strength(me, Arrives(me))], theirs = [TeamMind.Strength(search.Foe)];
        foreach (var a in o.Allies)
            if (!a.Dead && a.Kind == UnitKind.Hero && !a.Recalling && a.HealthFraction > 0.3 && Distance(a.Position, me.Position) <= BrushNear)
                ours.Add(TeamMind.Strength(a, Arrives(a)));
        foreach (var e in o.Enemies)
            if (!e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, search.Entry) <= BrushNear) theirs.Add(TeamMind.Strength(e, Arrives(e)));
        var hidden = Minded(o) ? o.Mind!.Lurkers(o, search.Entry, search.Foe.Id) : [];
        return TeamMind.Expect(ours, theirs, hidden) + ReadEdge(o) - _call.Edge;
    }

    /// <summary>
    /// Where the hero should be some seconds from now: straight on from where it was last seen, no further than its brush goes. A second
    /// spell takes the other guess, that it stopped just inside.
    /// </summary>
    private static Position2 BrushGuess(Observation o, BrushSearching search, double seconds)
    {
        var foe = search.Foe;
        if (search.Shots > 0 || foe.Immobile || Heading(foe) is not { } heading) return search.Entry;
        var on = Toward(foe.Position, heading, Math.Min(BrushLead, o.Time - search.Since + seconds) * foe.MoveSpeed);
        return o.Brush[search.Patch].MinBy(cell => Distance(cell, on));
    }

    /// <summary>A point ahead of the hero, the way it was seen walking; none when it stood.</summary>
    private static Position2? Heading(UnitView foe)
    {
        foreach (var point in foe.Path)
            if (Distance(point, foe.Position) > 25.0) return point;
        return null;
    }

    /// <summary>A spell into the brush on the way to anything else: a capture point, an altar, a camp.</summary>
    private bool ShootsBrush(Observation o, List<BrainAction> acts)
    {
        // Backing off in good health and well clear of the brush, it still spares one.
        if (_brush is not { } search || _option == Option.Retreat && (o.Self.Unit.HealthFraction < 0.5 || Distance(o.Self.Unit.Position, search.Entry) < 600.0) ||
            o.Self.Casting || o.Self.AttackWindup || o.Self.Buffs.Contains(PiercingArrow) ||
            Enemy(o, _focus) is { } focus && Distance(focus.Position, o.Self.Unit.Position) < o.Self.Unit.AttackRange + 300.0 || UnderEnemyTurret(o, o.Self.Unit.Position, TurretMargin) || !BlindShot(o, search, acts)) return false;
        Task = "brush";
        return true;
    }

    /// <summary>The search step of a decision; false when the ordinary decision goes on.</summary>
    private bool HuntBrush(Observation o, List<BrainAction> acts)
    {
        if (_brush is not { } search) return false;
        // A charged shot is let go by the ordinary casting (ChargedShot).
        if (o.Self.Buffs.Contains(PiercingArrow)) return false;
        var me = o.Self.Unit;
        if (UnderEnemyTurret(o, me.Position, TurretMargin))
        {
            _brush = null;
            return false;
        }
        // Another hero in reach is fought first.
        if (_option is Option.Retreat or Option.Allin or Option.Trade)
        {
            search.Going &= _option != Option.Retreat;
            return false;
        }
        // Nor in after a Singed whose trail leads there (LureScore).
        search.Going = search.Going && !(Tuning.CastSense && search.Foe.Buffs.Contains(Trail)) && EntersBrush(o, search);
        if (o.Self.Casting || o.Self.AttackWindup)
        {
            if (search.Going) Task = "brush";
            return search.Going;
        }
        if (search.Going && LightBrush(o, search, acts) || BlindShot(o, search, acts))
        {
            Task = "brush";
            return true;
        }
        var gap = Distance(me.Position, search.Entry);
        if (!search.Going)
        {
            // It does not wait in front of it: a step clear of whoever may come out, and the game goes on.
            if (gap >= 350.0 || o.Time - search.Since > 1.0 || BrushEdge(o, search) > -0.1) return false;
            Move(o, Toward(me.Position, search.Entry, -450.0), acts);
            Task = "brush";
            return true;
        }
        if (gap < BrushReach)
        {
            // In the brush and nobody there: a wounded hero is followed the way it was going (Hunt), any other is left.
            _brush = null;
            _brushEmpty.Add((search.Patch, o.Time));
            if (search.Foe.HealthFraction >= HuntHealth || Heading(search.Foe) is not { } heading) return false;
            _huntPoint = Toward(search.Foe.Position, heading, HuntBeyond);
            _huntUntil = o.Time + 2.0;
            _huntOn = true;
            return false;
        }
        Move(o, search.Entry, acts);
        Task = "brush";
        return true;
    }

    /// <summary>A Sight Ward it carries goes into the brush it is about to walk into, where its team has none.</summary>
    private bool LightBrush(Observation o, BrushSearching search, List<BrainAction> acts)
    {
        if (!search.Fought || Distance(o.Self.Unit.Position, search.Entry) > 600.0 || o.Wards.Any(w => Distance(w, search.Entry) < 500.0) ||
            _wardedPatch.TryGetValue(search.Patch, out var at) && o.Time - at < 170.0) return false;
        if (o.Self.Actives.FirstOrDefault(i => i.Item == BrainSeats.SightWard) is not { } ward) return false;
        _wardedPatch[search.Patch] = o.Time;
        acts.Add(BrainAction.Cast(ward.Slot, search.Entry));
        return true;
    }

    /// <summary>
    /// A ready area, line or cone spell where the hero should be: two at most into the brush of a hero it was fighting, one for any other,
    /// with the mana for it.
    /// </summary>
    private bool BlindShot(Observation o, BrushSearching search, List<BrainAction> acts)
    {
        if (search.Shots >= (search.Fought ? 2 : 1)) return false;
        var me = o.Self.Unit;
        foreach (var s in o.Self.Spells)
        {
            if (s.Slot >= Ultimate || !s.Ready || s.Rank == 0 || (s.Flags & AffectEnemies) == 0 || Passives.Contains(s.Name) ||
                IsDash(s) || s.Targeting is not (Area or Cone or Location or Direction) ||
                o.Time - _slotTried[s.Slot] < 1.0 || o.Time - _slotRefused[s.Slot] < 2.0) continue;
            if (o.Self.UsesMana && (search.Fought ? s.ManaCost > 0.5 * me.Mana : s.ManaCost > 0.35 * me.Mana || me.Mana < 0.25 * me.MaxMana)) continue;
            var range = EffectiveRange(s);
            var flight = s.MissileSpeed > 1.0 ? Distance(me.Position, search.Entry) / s.MissileSpeed : 0.0;
            var at = BrushGuess(o, search, s.CastTime + flight);
            var gap = Distance(me.Position, at);
            if (gap > range + (s.Targeting is Area or Location ? 0.5 * s.Radius : 0.0)) continue;
            if (gap > range) at = Toward(me.Position, at, range);
            if (s.Targeting is Cone or Direction && s.LineWidth > 0.0 && !Pierces.Contains(s.Name) && Blocked(o, me.Position, at, s.LineWidth)) continue;
            acts.Add(BrainAction.Cast(s.Slot, at));
            _slotTried[s.Slot] = o.Time;
            _attacking = 0;
            if (s.Name.Equals(PiercingArrow, StringComparison.OrdinalIgnoreCase)) _chargeAim = at;
            search.Shots++;
            return true;
        }
        return false;
    }
}

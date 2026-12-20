// NOT SUNDIAL (Amber Classic). Lee Sin's Insec, the owner's request of 19 December 2026 ("Apprendre à Leesin de InSec").
using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// Lee Sin's Insec: he gets behind an enemy champion, on the side away from his own team, and Dragon's Rage kicks it into his team or
/// under his turret. 1.0.0.132 scripts: BlindMonkRKick is cast on an enemy hero within 375 (its SpellData range); its script turns Lee
/// Sin to face the target and moves the target to the point (distance between them + 800) ahead of him (BBGetPointByUnitFacingOffset,
/// then BBMove at 1000, FURTHEST_WITHIN_RANGE, so a wall stops it): <see cref="InsecKick"/> units past where it stood, along the line
/// from Lee Sin to it. Safeguard (BlindMonkWOne) dashes to an allied unit within 700 at his speed + 1350, a ward included (its
/// SpellData flags carry the ward bit, SpellSystem.CastTargetAvailable; the script preloads SharedWardBuff). A Sight Ward is placed
/// within 600 (ItemService).
/// <para>
/// The ways behind, cheapest first: already there; Safeguard onto an allied hero or minion on the far side of it, in kick reach; a Sight Ward placed there,
/// then Safeguard onto it; Flash (400). With the target marked by Sonic Wave and out of those reaches, Resonating Strike takes him to
/// it first. Only on a champion with no other enemy champion within 1000 of it, his turret or his allies where it lands, Lee Sin over
/// 45% health, the energy for the steps, and the spot behind out of an enemy turret's reach. A step that does not happen within its
/// time gives the combo up for 6 s.
/// </para>
/// </summary>
public sealed partial class UtilityBrain
{
    /// <summary>BlindMonkRKick.luaobj: how far Dragon's Rage knocks its target.</summary>
    private const double InsecKick = 800.0;
    private const double InsecRRange = 375.0;
    private const double InsecWRange = 700.0;
    private const double InsecWardRange = 600.0;
    private const double InsecFlashRange = 400.0;
    /// <summary>A landing this close to his turret (its reach is 775) or to his allies' middle counts.</summary>
    private const double InsecLanding = 700.0;
    private const double InsecAlone = 1000.0;
    /// <summary>Landed this close to the spot behind, Lee Sin walks there rather than Flash.</summary>
    private const double InsecWalk = 250.0;

    private enum InsecStep : byte { None, Strike, Ward, Hop, Flash, Kick }

    private InsecStep _insecStep;
    private uint _insecTarget;
    private Position2 _insecWardAt;
    /// <summary>The unit Safeguard was cast onto, and when the cast went out (W no longer ready), -100 while not yet.</summary>
    private uint _insecHopOnto;
    private double _insecDashed = -100;
    private double _insecSince = -100;
    private double _insecOff = -100;

    /// <summary>How many Insec kicks went out this game, and how many combos were given up (diagnostics, never read by a decision).</summary>
    public int InsecKicks { get; private set; }
    public int InsecDropped { get; private set; }

    private bool Insec(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (!string.Equals(o.Self.Champion, "LeeSin", StringComparison.OrdinalIgnoreCase) || me.Dead)
        {
            _insecStep = InsecStep.None;
            return false;
        }
        var r = o.Self.Spells[Ultimate];
        var kickReady = r.Ready && r.Rank > 0 && r.Name.Equals("BlindMonkRKick", StringComparison.OrdinalIgnoreCase) &&
            o.Time - _slotRefused[Ultimate] >= 2.0;
        if (_insecStep != InsecStep.None)
        {
            // The kick went out: Dragon's Rage is down.
            if (_insecStep == InsecStep.Kick && !r.Ready)
            {
                _insecStep = InsecStep.None;
                InsecKicks++;
                return false;
            }
            var target = o.Enemies.FirstOrDefault(e => e.Id == _insecTarget && !e.Dead && e.Visible && e.Targetable);
            // A dash (Safeguard, Resonating Strike) shows as unable to move: no crowd control then.
            // Bench of 19 December 2026: Dragon's Rage pressed as the hop ended was refused (the dash's end holds him); in the kick step a
            // refusal or that hold only waits for the next press.
            var held = me.Immobile && _insecStep is not (InsecStep.Hop or InsecStep.Strike or InsecStep.Kick);
            if (_insecStep == InsecStep.Kick && r.Ready) kickReady = true;
            if (!kickReady || target is null || held || o.Time - _insecSince > InsecStepTime(_insecStep) ||
                InsecAnchor(o, target) is not { } anchor)
                return DropInsec(o);
            if (o.Self.Casting) { Task = "insec-wait"; return true; }
            return InsecGo(o, target, anchor, acts);
        }
        if (!kickReady || o.Time < _insecOff || me.Immobile || o.Self.Casting || me.HealthFraction < 0.45) return false;
        foreach (var e in o.Enemies.Where(e => e.Kind == UnitKind.Hero && !e.Dead && e.Visible && e.Targetable)
                     .OrderBy(e => Distance(e.Position, me.Position)))
        {
            if (Distance(e.Position, me.Position) > 1300.0) break;
            if (o.Enemies.Any(x => x.Id != e.Id && !x.Dead && x.Kind == UnitKind.Hero && Distance(x.Position, e.Position) < InsecAlone)) continue;
            if (InsecAnchor(o, e) is not { } anchor) continue;
            var spot = InsecSpot(o, e, anchor);
            if (UnderEnemyTurret(o, spot, TurretMargin) || (o.Walkable is { } walkable && !walkable(spot))) continue;
            _insecTarget = e.Id;
            _insecStep = InsecStep.Hop;
            _insecSince = o.Time;
            if (InsecGo(o, e, anchor, acts, starting: true)) return true;
            _insecStep = InsecStep.None;
        }
        return false;
    }

    /// <summary>Where the kicked champion should go: his nearest living turret, else his allied heroes' middle (two or more, or one
    /// over 40% health), and only when the kick lands it within <see cref="InsecLanding"/> of that spot and nearer than it was.</summary>
    private static Position2? InsecAnchor(Observation o, UnitView target)
    {
        var me = o.Self.Unit;
        var reach = InsecKick + InsecLanding;
        var turret = o.Structures.Where(t => t.Kind == UnitKind.Turret && t.Team == me.Team && !t.Dead && !t.Guardian &&
                Distance(t.Position, target.Position) < reach)
            .OrderBy(t => Distance(t.Position, target.Position)).FirstOrDefault();
        Position2? anchor = turret?.Position;
        if (anchor is null)
        {
            var friends = o.Allies.Where(a => !a.Dead && a.Kind == UnitKind.Hero && a.HealthFraction >= 0.4 &&
                Distance(a.Position, target.Position) < reach).ToList();
            if (friends.Count == 0) return null;
            anchor = new Position2(friends.Average(a => a.Position.X), friends.Average(a => a.Position.Z));
        }
        var gap = Distance(target.Position, anchor.Value);
        if (gap < 300.0) return null;
        var landing = Toward(target.Position, anchor.Value, InsecKick);
        var landed = Distance(landing, anchor.Value);
        return landed <= InsecLanding && landed < gap ? anchor : null;
    }

    /// <summary>The spot behind the target, on the side away from the anchor, close enough for Dragon's Rage.</summary>
    private static Position2 InsecSpot(Observation o, UnitView target, Position2 anchor) =>
        Toward(target.Position, anchor, -(target.Radius + o.Self.Unit.Radius + 40.0));

    /// <summary>Lee Sin stands where a kick is useful: from him, it lands the target near the anchor.</summary>
    private static bool InsecBehind(Observation o, UnitView target, Position2 anchor) => InsecBehind(o.Self.Unit.Position, target, anchor);

    /// <summary>
    /// A kick from <paramref name="me"/> is useful (owner, 19 December 2026: "the Insec must be useful, toward his turret or his
    /// allies"): the target lands, <see cref="InsecKick"/> further along the line from him to it, within <see cref="InsecLanding"/> of the
    /// anchor and nearer to it than it stands. Bench of 19 December 2026: a hop that ends a little to the side still counts.
    /// </summary>
    private static bool InsecBehind(Position2 me, UnitView target, Position2 anchor)
    {
        var (kx, kz) = (target.Position.X - me.X, target.Position.Z - me.Z);
        var kl = Math.Sqrt(kx * kx + kz * kz);
        if (kl < 1.0) return false;
        var landing = new Position2(target.Position.X + kx / kl * InsecKick, target.Position.Z + kz / kl * InsecKick);
        var landed = Distance(landing, anchor);
        return landed <= InsecLanding && landed < Distance(target.Position, anchor);
    }

    private static double InsecStepTime(InsecStep step) => step switch
    {
        InsecStep.Strike => 2.0,
        InsecStep.Hop => 2.0,
        InsecStep.Ward => 1.0,
        InsecStep.Kick => 0.8,
        _ => 1.5,
    };

    private bool InsecGo(Observation o, UnitView target, Position2 anchor, List<BrainAction> acts, bool starting = false)
    {
        var me = o.Self.Unit;
        var spot = InsecSpot(o, target, anchor);
        var reachR = InsecRRange + target.Radius;
        // Behind it and in reach: the kick.
        // The human hand holds a key back for a short gap after the previous one (UtilityBrain.Hand: _nextCast), so a key of the combo
        // pressed right after another may not have gone out: each one is pressed again, every 0.2 s, until its spell shows down.
        if (InsecBehind(o, target, anchor) && Distance(me.Position, target.Position) <= reachR)
        {
            if (_insecStep != InsecStep.Kick) Step(o, InsecStep.Kick, "insec-kick");
            else if (o.Time - _slotTried[Ultimate] < 0.2) { Task = "insec-kick"; return true; }
            acts.Add(BrainAction.Cast(Ultimate, target.Position, target.Id));
            _slotTried[Ultimate] = o.Time;
            _insecOff = o.Time + 6.0;
            Task = "insec-kick";
            return true;
        }
        if (_insecStep == InsecStep.Kick) return DropInsec(o);
        var energy = me.Mana;
        var w = o.Self.Spells[1];
        var wReady = w.Ready && w.Rank > 0 && w.Name.Equals("BlindMonkWOne", StringComparison.OrdinalIgnoreCase) && energy >= w.ManaCost &&
            o.Time - _slotRefused[1] >= 2.0;
        // Safeguard cast: pressed again while it has not gone out, then 0.5 s for the dash to land.
        if (!starting && _insecStep == InsecStep.Hop)
        {
            if (wReady)
            {
                var onto = o.WardUnits.Concat(o.Allies).Concat(o.Minions).FirstOrDefault(u => u.Id == _insecHopOnto && !u.Dead);
                if (onto is null || Distance(onto.Position, me.Position) > InsecWRange) return DropInsec(o);
                if (o.Time - _slotTried[1] >= 0.2)
                {
                    acts.Add(BrainAction.Cast(1, onto.Position, onto.Id));
                    _slotTried[1] = o.Time;
                }
                Task = "insec-hop";
                return true;
            }
            if (_insecDashed < _insecSince) _insecDashed = o.Time;
            if (o.Time - _insecDashed < 0.5) { Task = "insec-wait"; return true; }
        }
        // A Flash or Resonating Strike under way: let it land (the strike: until he is at the target, pressed again while Q is up).
        if (!starting && _insecStep == InsecStep.Flash && o.Time - _insecSince < 0.3) { Task = "insec-wait"; return true; }
        if (!starting && _insecStep == InsecStep.Strike && Distance(me.Position, target.Position) > target.Radius + me.Radius + 150.0)
        {
            var q2 = o.Self.Spells[0];
            if (q2.Ready && q2.Name.Equals("BlindMonkQTwo", StringComparison.OrdinalIgnoreCase) && o.Time - _slotTried[0] >= 0.2)
            {
                acts.Add(BrainAction.Cast(0, target.Position, target.Id));
                _slotTried[0] = o.Time;
            }
            Task = "insec-wait";
            return true;
        }
        // The ward placed: Safeguard onto it.
        if (_insecStep == InsecStep.Ward)
        {
            var ward = o.WardUnits.Where(u => !u.Dead && Distance(u.Position, _insecWardAt) < 200.0 && Distance(u.Position, me.Position) <= InsecWRange)
                .OrderBy(u => Distance(u.Position, _insecWardAt)).FirstOrDefault();
            if (ward is null)
            {
                if (o.Self.Actives.FirstOrDefault(i => i.Item == BrainSeats.SightWard) is { } again && o.Time - _insecWardTried >= 0.3)
                {
                    acts.Add(BrainAction.Cast(again.Slot, _insecWardAt));
                    _insecWardTried = o.Time;
                }
                Task = "insec-wait";
                return true;
            }
            if (!wReady) return DropInsec(o);
            return Hop(o, ward, acts);
        }
        var toSpot = Distance(me.Position, spot);
        // Safeguard onto an allied hero or minion already standing behind it (owner, 19 December 2026: "he can dash onto an ally too"):
        // any ally on the far side, close enough to it for Dragon's Rage once there.
        if (wReady)
        {
            var friend = o.Allies.Where(a => !a.Dead && a.Kind == UnitKind.Hero).Concat(o.Minions.Where(m => !m.Dead && m.Team == me.Team))
                .Where(u => Distance(u.Position, me.Position) <= InsecWRange && Distance(u.Position, target.Position) <= reachR - 25.0 &&
                            InsecBehind(u.Position, target, anchor))
                .OrderBy(u => Distance(u.Position, spot)).FirstOrDefault();
            if (friend is not null) return Hop(o, friend, acts);
        }
        // A Sight Ward there, then Safeguard.
        var sightWard = o.Self.Actives.FirstOrDefault(i => i.Item == BrainSeats.SightWard);
        if (wReady && sightWard is not null && toSpot <= InsecWardRange)
        {
            acts.Add(BrainAction.Cast(sightWard.Slot, spot));
            _insecWardAt = spot;
            _insecWardTried = o.Time;
            Step(o, InsecStep.Ward, "insec-ward");
            return true;
        }
        // Bench of 19 December 2026: landed beside the spot (the target walked on during the hop): a few steps there, before Flash.
        if (!starting && (_insecStep is InsecStep.Hop or InsecStep.Flash or InsecStep.Strike) && toSpot <= InsecWalk)
        {
            Move(o, spot, acts);
            Task = "insec-walk";
            return true;
        }
        // Flash there.
        var flash = o.Self.Summoners.FirstOrDefault(s => s.Ready && s.Name == "SummonerFlash");
        if (flash is not null && toSpot <= InsecFlashRange && o.Time - _summonerTried[flash.Slot] >= 1.0)
        {
            acts.Add(new BrainAction(BrainActionKind.Summoner, flash.Slot, me.Id, spot, spot));
            _summonerTried[flash.Slot] = o.Time;
            _summonerNotes.Add($"SummonerFlash insec target {target.Champion}");
            Step(o, InsecStep.Flash, "insec-flash");
            return true;
        }
        // Resonating Strike onto the marked target first, when a way behind is left for afterwards.
        var q = o.Self.Spells[0];
        var wayAfter = (wReady && sightWard is not null && energy - q.ManaCost >= w.ManaCost) || flash is not null;
        if (_insecStep != InsecStep.Strike && q.Ready && q.Name.Equals("BlindMonkQTwo", StringComparison.OrdinalIgnoreCase) && energy >= q.ManaCost &&
            wayAfter && SonicWaveMarks.Any(target.Buffs.Contains) && Distance(me.Position, target.Position) <= 1300.0 &&
            o.Time - _slotRefused[0] >= 2.0)
        {
            acts.Add(BrainAction.Cast(0, target.Position, target.Id));
            _slotTried[0] = o.Time;
            Step(o, InsecStep.Strike, "insec-strike");
            return true;
        }
        if (starting) return false;
        // On the way (a strike landing, a hop short): no way left now.
        return DropInsec(o);
    }

    private double _insecWardTried = -100;

    private bool Hop(Observation o, UnitView onto, List<BrainAction> acts)
    {
        acts.Add(BrainAction.Cast(1, onto.Position, onto.Id));
        _slotTried[1] = o.Time;
        _insecHopOnto = onto.Id;
        Step(o, InsecStep.Hop, "insec-hop");
        return true;
    }

    private void Step(Observation o, InsecStep step, string task)
    {
        _insecStep = step;
        _insecSince = o.Time;
        Task = task;
    }

    private bool DropInsec(Observation o)
    {
        _insecStep = InsecStep.None;
        _insecOff = o.Time + 6.0;
        InsecDropped++;
        return false;
    }
}

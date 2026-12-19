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
/// The ways behind, cheapest first: already there; Safeguard onto an allied hero or minion standing there; a Sight Ward placed there,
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

    private enum InsecStep : byte { None, Strike, Ward, Hop, Flash }

    private InsecStep _insecStep;
    private uint _insecTarget;
    private Position2 _insecWardAt;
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
            var target = o.Enemies.FirstOrDefault(e => e.Id == _insecTarget && !e.Dead && e.Visible && e.Targetable);
            if (!kickReady || target is null || me.Immobile || o.Time - _insecSince > InsecStepTime(_insecStep) ||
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
        return Distance(landing, anchor.Value) <= InsecLanding ? anchor : null;
    }

    /// <summary>The spot behind the target, on the side away from the anchor, close enough for Dragon's Rage.</summary>
    private static Position2 InsecSpot(Observation o, UnitView target, Position2 anchor) =>
        Toward(target.Position, anchor, -(target.Radius + o.Self.Unit.Radius + 40.0));

    /// <summary>Lee Sin stands behind the target: the kick from him to it points within ~25 degrees of the anchor.</summary>
    private static bool InsecBehind(Observation o, UnitView target, Position2 anchor)
    {
        var me = o.Self.Unit.Position;
        var (kx, kz) = (target.Position.X - me.X, target.Position.Z - me.Z);
        var (ax, az) = (anchor.X - target.Position.X, anchor.Z - target.Position.Z);
        var kl = Math.Sqrt(kx * kx + kz * kz);
        var al = Math.Sqrt(ax * ax + az * az);
        return kl > 1.0 && al > 1.0 && (kx * ax + kz * az) / (kl * al) >= 0.9;
    }

    private static double InsecStepTime(InsecStep step) => step switch
    {
        InsecStep.Strike => 2.0,
        InsecStep.Ward => 1.0,
        _ => 1.5,
    };

    private bool InsecGo(Observation o, UnitView target, Position2 anchor, List<BrainAction> acts, bool starting = false)
    {
        var me = o.Self.Unit;
        var spot = InsecSpot(o, target, anchor);
        var reachR = InsecRRange + target.Radius;
        // Behind it and in reach: the kick.
        if (InsecBehind(o, target, anchor) && Distance(me.Position, target.Position) <= reachR)
        {
            acts.Add(BrainAction.Cast(Ultimate, target.Position, target.Id));
            _slotTried[Ultimate] = o.Time;
            _insecStep = InsecStep.None;
            _insecOff = o.Time + 6.0;
            InsecKicks++;
            Task = "insec-kick";
            return true;
        }
        // A dash or a Flash under way: let it land (Resonating Strike: until he is at the target).
        if (!starting && ((_insecStep is InsecStep.Hop or InsecStep.Flash && o.Time - _insecSince < 0.5) ||
                          (_insecStep == InsecStep.Strike && Distance(me.Position, target.Position) > target.Radius + me.Radius + 150.0)))
        {
            Task = "insec-wait";
            return true;
        }
        var energy = me.Mana;
        var w = o.Self.Spells[1];
        var wReady = w.Ready && w.Rank > 0 && w.Name.Equals("BlindMonkWOne", StringComparison.OrdinalIgnoreCase) && energy >= w.ManaCost &&
            o.Time - _slotRefused[1] >= 2.0;
        // The ward placed: Safeguard onto it.
        if (_insecStep == InsecStep.Ward)
        {
            var ward = o.WardUnits.Where(u => !u.Dead && Distance(u.Position, _insecWardAt) < 200.0 && Distance(u.Position, me.Position) <= InsecWRange)
                .OrderBy(u => Distance(u.Position, _insecWardAt)).FirstOrDefault();
            if (ward is null) { Task = "insec-wait"; return true; }
            if (!wReady) return DropInsec(o);
            acts.Add(BrainAction.Cast(1, ward.Position, ward.Id));
            _slotTried[1] = o.Time;
            Step(o, InsecStep.Hop, "insec-hop");
            return true;
        }
        var toSpot = Distance(me.Position, spot);
        // Safeguard onto an allied hero or minion already standing behind it.
        if (wReady)
        {
            var friend = o.Allies.Where(a => !a.Dead && a.Kind == UnitKind.Hero).Concat(o.Minions.Where(m => !m.Dead && m.Team == me.Team))
                .Where(u => Distance(u.Position, spot) < 150.0 && Distance(u.Position, me.Position) <= InsecWRange)
                .OrderBy(u => Distance(u.Position, spot)).FirstOrDefault();
            if (friend is not null)
            {
                acts.Add(BrainAction.Cast(1, friend.Position, friend.Id));
                _slotTried[1] = o.Time;
                Step(o, InsecStep.Hop, "insec-hop");
                return true;
            }
        }
        // A Sight Ward there, then Safeguard.
        var sightWard = o.Self.Actives.FirstOrDefault(i => i.Item == BrainSeats.SightWard);
        if (wReady && sightWard is not null && toSpot <= InsecWardRange)
        {
            acts.Add(BrainAction.Cast(sightWard.Slot, spot));
            _insecWardAt = spot;
            Step(o, InsecStep.Ward, "insec-ward");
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

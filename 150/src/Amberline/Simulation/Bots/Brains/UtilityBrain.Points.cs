using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL (owner, 22 December 2026: the bots' overhaul, the plan by game mode). How a bot plays its team's errand on the Crystal Scar
/// (<see cref="TeamMind"/>, TeamMind.Points.cs): it takes a point, or keeps one, where any hit on the enemy that channels it is worth the fight.
/// </summary>
public sealed partial class UtilityBrain
{
    private const double PointGuard = 1300.0, PointLeash = 1500.0, PointStand = 300.0;

    /// <summary>The point its errand names, as its team sees it.</summary>
    private UnitView? PointOf(Observation o) => _errand.Target == 0 ? null : o.Points.FirstOrDefault(p => p.Id == _errand.Target);

    /// <summary>The point step of a decision; false when a fight is on (the ordinary decision plays it).</summary>
    private bool PlayPoint(Observation o, List<BrainAction> acts)
    {
        if (PointOf(o) is not { } point) return false;
        var me = o.Self.Unit;
        var foes = o.Enemies.Where(e => !e.Dead && e.Kind == UnitKind.Hero).ToList();
        var threatened = foes.Any(e => Distance(me.Position, e.Position) < 900.0);
        if (point.Team != me.Team)
        {
            if (o.Self.Casting) { Task = "capture"; return true; }
            if (threatened && !CapturesUnderCover(o)) return false;
            Task = "capture";
            if (Distance(me.Position, point.Position) <= CaptureReach - 10.0)
            {
                if (o.Time - _useTime < 1.0) return true;
                acts.Add(BrainAction.Use(point.Id, point.Position));
                _useTime = o.Time;
                return true;
            }
            var stand = Apart(o, Toward(point.Position, me.Position, CaptureStand));
            if (Distance(stand, point.Position) > CaptureReach) stand = Toward(point.Position, stand, CaptureReach);
            Move(o, stand, acts, avoidTurrets: false);
            return true;
        }
        if (o.Self.Casting || threatened) return false;
        Task = "keep";
        var away = Distance(me.Position, point.Position);
        if (away > PointGuard || foes.Any(e => Distance(e.Position, point.Position) < PointGuard))
        {
            Move(o, point.Position, acts, avoidTurrets: false);
            return true;
        }
        // Nobody there: the minions that come for the point are its gold, and each one that arrives takes from its meter.
        if (o.Self.AttackWindup) return true;
        var minion = o.Minions.Where(m => m.Team != me.Team && !m.Dead && m.Targetable && Distance(m.Position, point.Position) < 1000.0)
            .OrderBy(m => m.Health + Distance(m.Position, me.Position) * 0.3).FirstOrDefault();
        if (minion is not null) { Orbwalk(o, minion, acts); return true; }
        // It stands on the side the enemy comes from, under the point's own shots.
        var front = o.Points.Where(p => p.Team != me.Team).OrderBy(p => o.Mind!.Walk(p.Position, point.Position)).Select(p => p.Position)
            .Append(o.EnemyFountain).First();
        var spot = Apart(o, Toward(point.Position, front, PointStand));
        if (Distance(spot, me.Position) > 150.0) Move(o, spot, acts, avoidTurrets: false);
        return true;
    }

    /// <summary>On the Crystal Scar: the enemy channelling the point it keeps, or the one it takes.</summary>
    private bool ChannelsOurs(UnitView e) => e.Capturing != 0 && e.Capturing == _errand.Target;

    /// <summary>
    /// A hit is enough to break a channel: a keeper strikes the one that channels its point even in a fight it does not win, while it has
    /// the health for it.
    /// </summary>
    private bool BreakChannel(Observation o, out UnitView? channeller)
    {
        channeller = null;
        if (o.Map != CrystalScar || _errand.Kind != TeamMind.Errand.Keep) return false;
        var me = o.Self.Unit;
        channeller = o.Enemies.Where(e => !e.Dead && e.Targetable && ChannelsOurs(e)).OrderBy(e => Distance(e.Position, me.Position)).FirstOrDefault();
        return channeller is not null && Distance(channeller.Position, me.Position) < PointLeash && me.HealthFraction >= 0.3 &&
            (_call.Edge > -0.8 || !me.Melee && _call.Edge > -1.5);
    }

    /// <summary>A fight away from the point it is sent to brings nothing there: the team's plan already says who goes where.</summary>
    private bool OffErrand(Observation o, Position2 at) => o.Map == CrystalScar && _errand.Target != 0 && Distance(at, _errand.At) > PointLeash;

    /// <summary>Whether a hero is worth going for from its point: one it reaches from there, not one that draws it away.</summary>
    private bool OffPoint(Observation o, UnitView e) =>
        o.Map == CrystalScar && _errand.Target != 0 && Distance(e.Position, _errand.At) > PointLeash && Distance(e.Position, o.Self.Unit.Position) >
        o.Self.Unit.AttackRange + o.Self.Unit.Radius + e.Radius + 150.0;
}

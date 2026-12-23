using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL (owner, 22 December 2026: "three bots at the door of our base, and they still will not go for the nexus turrets"). A lane's
/// route ends at its innermost turret, some 3000 short of the nexus, and a bot that waits for its wave waits on the route: at the door. Its
/// own rules for striking a structure counted only those already standing by it, so from the door each of them was alone against whoever
/// defended, and none went in. Once its team goes for what is left of the base, it counts those it walks with, and waits, when it has
/// to, by the structure and out of its reach.
/// </summary>
public sealed partial class UtilityBrain
{
    /// <summary>The structure of the open base (or the inhibitor) its team goes for now, as long as the team does not leave the fight there.</summary>
    private UnitView? Breach(Observation o)
    {
        if (!TeamMind.Breaches(Tuning, o) || !Minded(o) || o.Mind!.Laning || _errand.Kind != TeamMind.Errand.Press || _errand.Depth < 1.0) return null;
        if (_errand.Why != "end" && (o.Self.Unit.HealthFraction < 0.4 || _call.Stance is TeamMind.Stance.Leave or TeamMind.Stance.Gather)) return null;
        foreach (var s in o.Structures)
            if (s.Id == _errand.Target) return s.Dead || (s.RoleLane >= 0 && s.Kind != UnitKind.Inhibitor) ? null : s;
        return null;
    }

    private UnitView? _breach;

    /// <summary>
    /// On its way to what a won fight has opened: the waves on the way are left. One of five shot minions for forty seconds at the far end of the
    /// middle lane while the others were at the nexus's turret.
    /// </summary>
    private bool Marches(Observation o) => Minded(o) && o.Mind!.Rout && _errand.Kind == TeamMind.Errand.Press && Distance(_errand.At, o.Self.Unit.Position) > 2500.0;

    /// <summary>
    /// It strikes the turret its team takes without a wave (Orders.Bare), one of three or more, and stays under its shots until it is under half of
    /// its health; then the turret takes the next one.
    /// </summary>
    private bool Storms(Observation o) => Minded(o) && o.Mind!.Closes && _errand is { Kind: TeamMind.Errand.Press, Bare: true } && o.Self.Unit.HealthFraction >= 0.45 &&
        o.Structures.FirstOrDefault(s => s.Id == _errand.Target) is { Dead: false } s && Distance(s.Position, o.Self.Unit.Position) < 1500.0 && Company(o, s) >= Math.Min(3, o.Lanes.Count);

    /// <summary>A minion of the waves it is there for: its lane's, and within the enemy base, where the three lanes meet, any.</summary>
    private bool Waves(Observation o, UnitView m) => m.Lane == o.LaneId || _breach is not null && m.Kind == UnitKind.Minion;

    /// <summary>Those of its side who go for a structure with it: by it already, or by this bot.</summary>
    private static int Company(Observation o, UnitView s) => 1 + o.Allies.Count(a => !a.Dead && !a.Recalling && a.HealthFraction >= 0.25 &&
        (Distance(a.Position, s.Position) < 1500.0 || Distance(a.Position, o.Self.Unit.Position) < 1500.0));

    /// <summary>Where it waits for its wave: on the way in to the structure, just out of the reach of every turret of theirs.</summary>
    private Position2 BreachStand(Observation o, UnitView s)
    {
        var me = o.Self.Unit;
        var door = LanePoint(o, 1.0);
        var way = Distance(door, s.Position);
        // It walks in with its wave, a step before it, so that it reaches the turret.
        var wave = o.Minions.Where(m => m.Team == me.Team && !m.Dead && Distance(m.Position, s.Position) < way + 1000.0)
            .Select(m => Distance(m.Position, s.Position)).DefaultIfEmpty(way).Min();
        var nearest = s.Kind == UnitKind.Turret ? s.AttackRange : s.Radius + 300.0;
        for (var from = _errand.Bare ? nearest : Math.Clamp(wave - 200.0, nearest, Math.Max(nearest, way)); from < way; from += 100.0)
        {
            var at = Toward(s.Position, door, from);
            if (o.Structures.All(t => t.Dead || t.Team == me.Team || t.Kind != UnitKind.Turret ||
                    Distance(t.Position, at) > t.AttackRange + t.Radius + me.Radius + TurretMargin + 50.0)) return at;
        }
        return door;
    }
}

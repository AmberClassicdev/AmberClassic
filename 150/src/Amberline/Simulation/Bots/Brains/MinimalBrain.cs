// Ported in part from the Sundial server (src/core/brain_utility.cpp), https://git.riotzed.com/RiotZed/server-public
// Copyright (c) 2026 the Sundial authors. MIT License: see Brains/LICENSE-Sundial.txt.
using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL. Step 1 of the Sundial port: the smallest brain that plays a lane. It farms its assigned lane (last hits; else the
/// weakest minion in reach while no enemy hero is near, which pushes the wave; else it holds behind its wave's front out of the enemy
/// turrets' reach), backs off a turret that shoots it, and goes home when its health is low
/// (Recall when nothing is near, else a walk back along the lane), returning once healed. It spends skill points (ultimate first,
/// then one point in each basic spell, then the first basic spell). It buys nothing, casts no spell and fights no hero: those are
/// the utility brain's (step 2).
/// <para>The lane geometry (progress, lane point, turret reach, click rate, last-hit test) follows Sundial's utility brain so step 2
/// can grow from it.</para>
/// </summary>
public sealed class MinimalBrain : IBrain
{
    // Sundial brain_utility.cpp constants.
    internal const double TurretMargin = 120.0;
    private const double ReclickSeconds = 0.7;
    private const double HandSeconds = 0.25;
    private const double HoldSwapSeconds = 0.6;
    private const double LaneStep = 1000.0;
    /// <summary>Health share under which it goes home, and over which, at its fountain, it comes back.</summary>
    internal const double RetreatBelow = 0.3;
    internal const double ReturnAbove = 0.9;
    /// <summary>No enemy hero within this, nor enemy minion within <see cref="RecallMinionClear"/>: Recall is safe.</summary>
    private const double RecallHeroClear = 1400.0;
    private const double RecallMinionClear = 800.0;
    private const double RecallRetrySeconds = 4.0;
    private const double FountainRadius = 800.0;

    private Position2? _goal;
    private double _goalTime = double.NegativeInfinity;
    private uint _attacking;
    private double _attackTime = double.NegativeInfinity;
    private double _holdTime = double.NegativeInfinity;
    private double _holdSide = 1.0;
    private double _lastUpgrade = double.NegativeInfinity;
    private readonly bool[] _upgradeRefused = new bool[4];
    private double _recallAt = double.NegativeInfinity;
    private bool _retreating;

    public string Task { get; private set; } = "none";

    public void Decide(Observation o, List<BrainAction> acts)
    {
        Array.Clear(_upgradeRefused);
        foreach (var result in o.Results)
        {
            if (result.Accepted) continue;
            switch (result.Action.Kind)
            {
                case BrainActionKind.Upgrade: _upgradeRefused[result.Action.Slot & 3] = true; break;
                case BrainActionKind.Move or BrainActionKind.Attack: _goal = null; _attacking = 0; break;
                // A refused Recall (moving, a dash, ...) is tried again a little later.
                case BrainActionKind.Cast: _recallAt = o.Time - RecallRetrySeconds + 1.0; break;
            }
        }
        var me = o.Self.Unit;
        Learn(o, acts);
        if (me.Dead)
        {
            Task = "dead";
            _retreating = false;
            _goal = null;
            _attacking = 0;
            return;
        }
        if (o.Lane.Count < 2) { Task = "no-lane"; return; }

        var hp = me.HealthFraction;
        var atFountain = Distance(me.Position, o.OwnFountain) < FountainRadius;
        if (hp < RetreatBelow) _retreating = true;
        else if (_retreating && atFountain && hp >= ReturnAbove) _retreating = false;
        if (_retreating) { Retreat(o, acts, atFountain); return; }

        // A turret shooting it: step back along the lane out of its reach.
        if (TurretTargetsMe(o))
        {
            Task = "turret";
            Move(o, KeepOutOfTurrets(o, LanePoint(o, Progress(o, me.Position) - 600.0 / LaneLength(o))), acts);
            return;
        }
        Farm(o, acts);
    }

    private void Retreat(Observation o, List<BrainAction> acts, bool atFountain)
    {
        var me = o.Self.Unit;
        if (atFountain)
        {
            Task = "heal";
            if (_goal is null || Distance(me.Position, o.OwnFountain) > 300.0) Move(o, o.OwnFountain, acts);
            return;
        }
        if (me.Recalling) { Task = "recall"; return; }
        var safe = !o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < RecallHeroClear) &&
                   !o.Minions.Any(m => m.Team != me.Team && !m.Dead && Distance(m.Position, me.Position) < RecallMinionClear) &&
                   !TurretTargetsMe(o);
        if (safe && o.Self.RecallReady && !o.Self.Casting && o.Time - _recallAt >= RecallRetrySeconds)
        {
            Task = "recall";
            acts.Add(BrainAction.Cast(BrainPackets.RecallSlot, me.Position));
            _recallAt = o.Time;
            _goal = null;
            _attacking = 0;
            return;
        }
        // Not safe to channel: walk home along its lane, then straight to the fountain once out of it.
        Task = "retreat";
        var here = Progress(o, me.Position);
        var goal = here > 0.08 ? LanePoint(o, here - LaneStep / LaneLength(o)) : o.OwnFountain;
        Move(o, KeepOutOfTurrets(o, goal), acts);
    }

    private void Farm(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        // The front: its foremost lane minion, else a quarter of the route (Sundial's play()).
        var front = 0.25;
        foreach (var m in o.Minions)
            if (m.Team == me.Team && !m.Dead && m.Lane == o.LaneId)
                front = Math.Max(front, Progress(o, m.Position));
        var hp = me.HealthFraction;
        var back = ((me.Melee ? 120.0 : 0.5 * Math.Min(me.AttackRange, 550.0)) + (hp < 0.4 ? 700.0 : 0.0)) / LaneLength(o);
        var stand = KeepOutOfTurrets(o, LanePoint(o, front - back));

        // Far from its lane (a respawn, a return from the fountain): walk the route there first.
        if (Distance(me.Position, stand) > 1500.0)
        {
            Task = "walk";
            MoveOnLane(o, stand, acts);
            return;
        }

        // Last hits (Sundial's farm option): a minion its next attack kills, else stand in reach of the one about to fall, else push
        // the wave on the weakest minion in reach while no enemy hero is near.
        UnitView? kill = null, next = null, weakest = null;
        foreach (var m in o.Minions)
        {
            if (m.Team == me.Team || m.Dead || !m.Targetable || m.Lane != o.LaneId || UnderEnemyTurret(o, m.Position, 0.0)) continue;
            var d = Distance(m.Position, me.Position);
            var hit = Hit(me, m);
            if (d <= me.AttackRange + me.Radius + m.Radius + 400.0 && m.HealthAtAttack <= 2.0 * hit &&
                (next is null || m.Health < next.Health))
                next = m;
            if (d > me.AttackRange + me.Radius + m.Radius + 300.0) continue;
            if (LastHitNow(me, m) && (kill is null || m.Health < kill.Health)) kill = m;
            if (weakest is null || m.Health < weakest.Health) weakest = m;
        }
        if (kill is not null && !o.Self.AttackWindup)
        {
            Task = "last-hit";
            Attack(o, kill.Id, kill.Position, acts);
            return;
        }
        if (next is not null)
        {
            Task = "wait-hit";
            var reach = me.AttackRange + me.Radius + next.Radius;
            if (Distance(next.Position, me.Position) > reach - 40.0)
                Hold(o, KeepOutOfTurrets(o, Toward(next.Position, me.Position, reach - 60.0)), acts);
            return;
        }
        if (weakest is not null && !o.Self.AttackWindup && !o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 800.0))
        {
            Task = "push";
            Attack(o, weakest.Id, weakest.Position, acts);
            return;
        }
        Task = "farm";
        if (_attacking == 0 || o.Minions.All(m => m.Id != _attacking)) Hold(o, stand, acts);
    }

    // --- skill points (Sundial's learn(), without its spell-flag ordering: Q, W, E in slot order) ---

    private void Learn(Observation o, List<BrainAction> acts)
    {
        if (o.Self.SkillPoints <= 0 || o.Time - _lastUpgrade < 0.2) return;
        var spells = o.Self.Spells;
        int? slot = null;
        if (spells[3].Upgradeable && !_upgradeRefused[3]) slot = 3;
        else
        {
            for (var s = 0; s < 3 && slot is null; s++)
                if (spells[s].Rank == 0 && spells[s].Upgradeable && !_upgradeRefused[s]) slot = s;
            for (var s = 0; s < 3 && slot is null; s++)
                if (spells[s].Upgradeable && !_upgradeRefused[s]) slot = s;
        }
        if (slot is int chosen)
        {
            acts.Add(BrainAction.Upgrade(chosen));
            _lastUpgrade = o.Time;
        }
    }

    // --- orders, with a player's click rate (Sundial's move(), move_on_lane(), attack(), hold()) ---

    private void Move(Observation o, Position2 point, List<BrainAction> acts)
    {
        point = AvoidTurrets(o, point);
        var me = o.Self.Unit;
        var walking = me.Path.Count != 0;
        var reclick = walking && Distance(me.Position, point) > 600.0 && o.Time - _goalTime >= ReclickSeconds;
        if (_goal is Position2 goal && Distance(goal, point) < 150.0 && (walking || Distance(me.Position, point) < 100.0) &&
            _attacking == 0 && !reclick)
            return;
        if (o.Time - _goalTime < HandSeconds && _goal is Position2 recent && Distance(recent, point) < 400.0 && _attacking == 0)
            return;
        acts.Add(BrainAction.Move(point));
        _goal = point;
        _goalTime = o.Time;
        _attacking = 0;
    }

    private void MoveOnLane(Observation o, Position2 point, List<BrainAction> acts)
    {
        var here = Progress(o, o.Self.Unit.Position);
        var step = LaneStep / LaneLength(o);
        Move(o, LanePoint(o, Math.Clamp(Progress(o, point), here - step, here + step)), acts);
    }

    private void Attack(Observation o, uint target, Position2 at, List<BrainAction> acts)
    {
        if (_attacking == target && (o.Self.Unit.AttackTarget == target || o.Time - _attackTime < 1.0)) return;
        acts.Add(BrainAction.Attack(target, at));
        _attacking = target;
        _attackTime = o.Time;
        _goal = null;
    }

    private void Hold(Observation o, Position2 point, List<BrainAction> acts)
    {
        if (Distance(o.Self.Unit.Position, point) > 1000.0) { MoveOnLane(o, point, acts); return; }
        if (o.Time - _holdTime >= HoldSwapSeconds)
        {
            _holdSide = -_holdSide;
            _holdTime = o.Time;
        }
        var vx = o.EnemyFountain.X - o.OwnFountain.X;
        var vz = o.EnemyFountain.Z - o.OwnFountain.Z;
        var length = Math.Sqrt(vx * vx + vz * vz);
        if (length > 0.0) point = new Position2(point.X - vz / length * 120.0 * _holdSide, point.Z + vx / length * 120.0 * _holdSide);
        Move(o, point, acts);
    }

    // --- lane geometry (Sundial's lane_length(), project_lane(), progress(), lane_point()) ---

    internal static double LaneLength(Observation o)
    {
        var length = 0.0;
        for (var i = 1; i < o.Lane.Count; i++) length += Distance(o.Lane[i - 1], o.Lane[i]);
        return Math.Max(1.0, length);
    }

    internal static double Progress(Observation o, Position2 p)
    {
        double along = 0.0, bestAlong = 0.0, best = double.MaxValue;
        for (var i = 1; i < o.Lane.Count; i++)
        {
            var a = o.Lane[i - 1];
            var b = o.Lane[i];
            var dx = b.X - a.X;
            var dz = b.Z - a.Z;
            var squared = dx * dx + dz * dz;
            var length = Math.Sqrt(squared);
            var t = squared > 0.0 ? Math.Clamp(((p.X - a.X) * dx + (p.Z - a.Z) * dz) / squared, 0.0, 1.0) : 0.0;
            var x = p.X - (a.X + t * dx);
            var z = p.Z - (a.Z + t * dz);
            var d = x * x + z * z;
            if (d < best) { best = d; bestAlong = along + t * length; }
            along += length;
        }
        return bestAlong / LaneLength(o);
    }

    internal static Position2 LanePoint(Observation o, double t)
    {
        var remaining = Math.Clamp(t, 0.0, 1.0) * LaneLength(o);
        for (var i = 1; i < o.Lane.Count; i++)
        {
            var a = o.Lane[i - 1];
            var b = o.Lane[i];
            var length = Distance(a, b);
            if (remaining <= length && length > 0.0)
            {
                var f = remaining / length;
                return new Position2(a.X + f * (b.X - a.X), a.Z + f * (b.Z - a.Z));
            }
            remaining -= length;
        }
        return o.Lane[^1];
    }

    // --- turrets (Sundial's enemy_turret_covering(), turret_targets_me(), turret_tanked(), keep_out_of_turrets, avoid_turrets()) ---

    internal static UnitView? EnemyTurretCovering(Observation o, Position2 p, double margin)
    {
        var me = o.Self.Unit;
        foreach (var s in o.Structures)
            // Amber Classic (Crystal Scar): a point under the other team's Garrison deals a fifth of its damage, so it covers nothing.
            if (s.Kind == UnitKind.Turret && s.Team != me.Team && !s.Dead && !(s.Guardian && s.GarrisonDebuffed) &&
                Distance(s.Position, p) <= s.AttackRange + s.Radius + me.Radius + margin)
                return s;
        return null;
    }

    internal static bool UnderEnemyTurret(Observation o, Position2 p, double margin) => EnemyTurretCovering(o, p, margin) is not null;

    internal static bool TurretTargetsMe(Observation o)
    {
        var me = o.Self.Unit;
        return o.Structures.Any(s => s.Kind == UnitKind.Turret && s.Team != me.Team && !s.Dead && s.AttackTarget == me.Id &&
            Distance(s.Position, me.Position) <= s.AttackRange + s.Radius + me.Radius + TurretMargin);
    }

    internal static bool TurretTanked(Observation o, UnitView turret)
    {
        if (turret.AttackTarget == o.Self.Unit.Id) return false;
        var tanks = 0;
        foreach (var m in o.Minions)
            if (m.Team == o.Self.Unit.Team && !m.Dead && Distance(m.Position, turret.Position) < turret.AttackRange) tanks++;
        return tanks >= 3;
    }

    internal static Position2 KeepOutOfTurrets(Observation o, Position2 p)
    {
        for (var i = 0; i < 20 && EnemyTurretCovering(o, p, TurretMargin) is { } turret; i++)
        {
            if (TurretTanked(o, turret)) break;
            p = LanePoint(o, Progress(o, p) - 0.02);
        }
        return p;
    }

    private static Position2 AvoidTurrets(Observation o, Position2 point) => AvoidTurretsOf(o, point);

    /// <param name="held">Sundial (93af415c): the turret whose reach the bot stood in; until it is beyond the edge plus the margin again,
    /// it waits at that edge instead of walking around it (0: none).</param>
    /// <param name="leave">Sundial (f252daa6): whether a goal sent back to the held edge is pushed 600 further out along the same radius.</param>
    internal static Position2 AvoidTurretsOf(Observation o, Position2 point, uint held = 0, Func<UnitView, double, bool>? leave = null)
    {
        var me = o.Self.Unit;
        for (var pass = 0; pass < 3; pass++)
        {
            var changed = false;
            foreach (var s in o.Structures)
            {
                if (s.Kind != UnitKind.Turret || s.Team == me.Team || s.Dead || TurretTanked(o, s)) continue;
                var reach = s.AttackRange + s.Radius + me.Radius + TurretMargin;
                var edge = reach + 100.0;
                if (Distance(me.Position, s.Position) < reach || (held != 0 && s.Id == held && Distance(me.Position, s.Position) < edge + TurretMargin))
                {
                    var away = (point.X - me.Position.X) * (me.Position.X - s.Position.X) +
                               (point.Z - me.Position.Z) * (me.Position.Z - s.Position.Z);
                    if (Distance(point, s.Position) >= reach && away >= 0.0) continue;
                    var from = Distance(me.Position, s.Position) > 1.0 ? me.Position : o.OwnFountain;
                    point = Toward(s.Position, from, leave is not null && leave(s, edge) ? edge + 600.0 : edge);
                    changed = true;
                    continue;
                }
                var (gap, t) = SegmentDistance(s.Position, me.Position, point);
                if (gap >= reach) continue;
                var nearest = new Position2(me.Position.X + t * (point.X - me.Position.X), me.Position.Z + t * (point.Z - me.Position.Z));
                if (Distance(nearest, s.Position) <= 1.0)
                {
                    var vx = point.X - me.Position.X;
                    var vz = point.Z - me.Position.Z;
                    var left = new Position2(s.Position.X - vz, s.Position.Z + vx);
                    var right = new Position2(s.Position.X + vz, s.Position.Z - vx);
                    nearest = Distance(left, o.OwnFountain) < Distance(right, o.OwnFountain) ? left : right;
                }
                point = Toward(s.Position, nearest, edge);
                changed = true;
            }
            if (!changed) break;
        }
        return point;
    }

    // --- last hits (Sundial's last_hit_now(), with the forecast on) ---

    internal static double Hit(UnitView me, UnitView m) => me.AttackDamage * 100.0 / (100.0 + Math.Max(0.0, m.Armor));

    internal static bool LastHitNow(UnitView me, UnitView m)
    {
        var hit = Hit(me, m);
        // Amber Classic (owner, 18 December 2026: "really improve the farming"): a minion the hits already on their way kill before this
        // one lands (forecast at or under 0) is not swung at: the swing would be lost and the attack's cooldown with it.
        return m.HealthAtAttack > 0.0 && m.HealthAtAttack <= hit;
    }

    /// <summary>1.0.0.150: a lane's turret pierces 30% of the armor (TurretRules); a fountain's turret and a capture point's guardian do not.</summary>
    internal const double TurretPierce = 0.3;

    /// <summary>One shot of a structure on this much armor.</summary>
    internal static double TurretShot(UnitView turret, double armor, bool pierces = true) =>
        turret.AttackDamage * 100.0 / (100.0 + (!pierces || turret.Shrine || turret.Guardian ? 1.0 : 1.0 - TurretPierce) * Math.Max(0.0, armor));

    // --- vectors ---

    internal static double Distance(Position2 a, Position2 b)
    {
        var dx = a.X - b.X;
        var dz = a.Z - b.Z;
        return Math.Sqrt(dx * dx + dz * dz);
    }

    /// <summary>The point <paramref name="length"/> from <paramref name="from"/> toward <paramref name="to"/>.</summary>
    internal static Position2 Toward(Position2 from, Position2 to, double length)
    {
        var d = Distance(from, to);
        if (d <= 1e-6) return from;
        return new Position2(from.X + (to.X - from.X) / d * length, from.Z + (to.Z - from.Z) / d * length);
    }

    private static (double Gap, double T) SegmentDistance(Position2 p, Position2 a, Position2 b)
    {
        var dx = b.X - a.X;
        var dz = b.Z - a.Z;
        var squared = dx * dx + dz * dz;
        var t = squared > 0.0 ? Math.Clamp(((p.X - a.X) * dx + (p.Z - a.Z) * dz) / squared, 0.0, 1.0) : 0.0;
        return (Distance(p, new Position2(a.X + t * dx, a.Z + t * dz)), t);
    }
}

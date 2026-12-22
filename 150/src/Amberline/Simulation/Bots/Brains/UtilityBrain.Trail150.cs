using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>NOT RETAIL (owner, 22 December 2026: "the bots should not chase a Singed with his trail").</summary>
public sealed partial class UtilityBrain
{
    /// <summary>
    /// What Poison Trail (PoisonTrail, PoisonTrailApplicator, PoisonTrailTarget of the scripts) does: a cloud every 90 units behind him, each
    /// there for 3.5 seconds and 180 wide, 22 to 70 magic damage a second and 0.3 of his ability power, two seconds more once out of it.
    /// </summary>
    private const string Trail = "PoisonTrail";
    private const double TrailLingers = 2.0, TrailWorth = 0.2;

    /// <summary>
    /// A hero with his trail on who walks off out of its reach leads it through his poison. It follows only to finish him: it catches him, or has
    /// a spell that does, and he falls before the poison has taken a fifth of the health it has left.
    /// </summary>
    private bool Lures(Observation o, UnitView e)
    {
        var me = o.Self.Unit;
        if (!Tuning.CastSense || e.Dead || e.Immobile || !e.Buffs.Contains(Trail) || e.Path.Count == 0) return false;
        var gap = Distance(e.Position, me.Position);
        var away = gap - me.AttackRange - me.Radius - e.Radius;
        if (away <= 0.0 || Distance(e.Path[^1], me.Position) < gap + 50.0) return false;
        if (UndyingNow(me)) return false;
        var plan = PlanOn(o, e, reached: true);
        if (plan.Dealt < e.Health) return true;
        var faster = me.MoveSpeed - e.MoveSpeed;
        var mover = o.Self.Spells.Any(s => s.Ready && s.Rank > 0 && (s.Facts.Move & (SpellMove.Dash | SpellMove.Blink)) != 0 && EffectiveRange(s) + 50.0 >= away);
        var chase = mover ? 0.5 : faster > 5.0 ? away / faster : 99.0;
        // His rank is not shown: he takes it first, a point every other level.
        var rank = Math.Clamp((e.Level + 1) / 2, 1, 5);
        var poison = (10.0 + 12.0 * rank + 0.3 * e.AbilityPower) * 100.0 / (100.0 + Math.Max(0.0, me.SpellBlock));
        return (chase + 1.5 + TrailLingers) * poison > TrailWorth * me.Health;
    }

    private static bool UndyingNow(UnitView u) => u.UndyingFor > 1.0 || u.InvulnerableFor > 1.0;

    /// <summary>The hero of its all-in or trade that lures it is left for another in its reach, or for what it was doing.</summary>
    private void LureScore(Observation o, ref double bestAllin, ref double bestTrade)
    {
        var me = o.Self.Unit;
        if (bestAllin > 0.0 && Enemy(o, _allinTarget) is { } prey && Lures(o, prey))
        {
            var other = o.Enemies.Where(e => !e.Dead && e.Targetable && e.Kind == UnitKind.Hero && e.Id != prey.Id && e.InvulnerableFor <= 1.0 && !Lures(o, e) &&
                    Distance(e.Position, me.Position) <= me.AttackRange + me.Radius + e.Radius + 300.0 && !UnderEnemyTurret(o, e.Position, 0.0))
                .OrderBy(e => e.Health).FirstOrDefault();
            if (other is null) bestAllin = 0.0;
            else _allinTarget = other.Id;
        }
        if (bestTrade > 0.0 && Enemy(o, _tradeTarget) is { } traded && Lures(o, traded)) bestTrade = 0.0;
    }
}

using Amberline.Core;

namespace Amberline.Simulation.Combat;

public sealed partial class CombatService
{
    /// <summary>
    /// NOT RETAIL, patch 150: a basic attack that lands where a leap lands (Rengar's Unseen Predator, BBLeapAttack150). Riot's 1.0.0.151
    /// server sent no attack packet for it: the damage of an attack (0x62 with the attack bit) reached the leap's target as Rengar landed,
    /// 230 of 247 leaps in the spectator replays, and his next attack started from that hit. So it is a whole swing with no windup and no
    /// 0x0D: the pre-attack hooks run (BasicAttackDamage), the launch hooks run, the hit lands on the next combat step with its on-hit
    /// hooks, and the attack timer starts over. False when the attacker cannot attack the target now.
    /// </summary>
    public bool LeapAttack150(Entity attacker, Entity target)
    {
        if (!CanAttack(attacker, target, committed: true)) return false;
        Geometry.FaceTowards(attacker, target.Position);
        var missileNetId = _world.Allocate(UnitType.Missile);
        var result = BasicAttackDamage(attacker, target);
        attacker.SkipNextAutoAttack = false;
        attacker.ReplacedSwing = null;
        // The next attack on the same target is not a follow-up of a swing the clients saw: it carries its position again (0x1D).
        AttackWire150.End(attacker);
        attacker.AttackCooldown = attacker.AttackPeriod;
        if (attacker.UnitType == UnitType.Hero) _hooks.OnBasicAttackSent(attacker, target, missileNetId);
        RevealAtCastFrame(attacker, target);
        if (result.Damage <= 0.0 && !result.Missed && !result.Dodged) return true;
        var queued = new PendingHit(attacker.NetId, target.NetId, result.Damage,
            DamageType.Physical, DamageSourceKind.Basic, 0.0,
            attacker.Position, attacker.MissileSpeed, missileNetId, Outcome: result.Outcome)
        {
            TargetChampionDeaths = target.ChampionDeaths,
            TargetYorickRevival = target.YorickRevival,
            AttackOverride = CombatRules.HasAttackOverride(attacker),
            TargetLastOffset = target.Position - attacker.Position,
        };
        _pendingHits.Add(queued);
        _hooks.OnBasicAttackLaunch(attacker, target, missileNetId);
        return true;
    }
}

using Amberline.Core;
using Amberline.Scripting.Lua;
using LuaValue = Amberline.Scripting.Lua.LuaValue;

namespace Amberline.Simulation.Ai;

/// <summary>
/// NOT 1.0.0.150, by the project owner's decision of 23 December 2026: a camp monster fights the closest enemy, the rule of 1.0.0.152.
/// Patch notes V1.0.0.152: "Jungle monsters now attack the closest target rather than chasing their original target"; the leash
/// replacements go from 3 to 10. In 1.0.0.150 a monster keeps the first unit that hit it, which is why Elise's spiderlings were ignored.
/// The rules below were read in the Leashed.luaobj of game release 0.0.0.137 (exe 1.0.0.152) and written here by hand; every other
/// callback is still the 1.0.0.150 file's. Three things of the 1.0.0.152 file are left out:
/// - the branch for a target that is not a hero (IsHeroAI): it repeats a test that has just failed, so it never runs;
/// - the removal of the GetAmImmovable tests: Baron and Vilemaw keep the 1.0.0.150 way of giving up a target out of their reach, since
///   nothing in the 1.0.0.152 file ends the fight of a monster that cannot walk;
/// - the note's 50% bonus damage to non-champions, which is not in this file: it is CombatRules.MonsterAttackAmp152.
/// </summary>
public sealed partial class LuaAiInstance
{
    /// <summary>LEASH_COUNTER_THRESHOLD of the 1.0.0.152 file; the 1.0.0.150 one compares with 2.</summary>
    public const double LeashCounterThreshold152 = 10.0;

    /// <summary>How much closer (centre to centre) an enemy has to be than the target the monster has.</summary>
    public const double CloserTargetMargin152 = 25.0;

    private const double Taunted = 5.0, Feared = 6.0, Retreating = 7.0, Attacking = 31.0, Fleeing = 33.0;
    private const double RoamInactive = 0.0, RoamHostile = 1.0, RoamRunInFear = 2.0;

    /// <summary>
    /// Replaces the script's target callbacks once its main chunk has defined them. An engine with no target search attached
    /// (<see cref="LuaAiHooks150.FindTargetNearPosition"/>) keeps the shipped ones.
    /// </summary>
    private void InstallClosestTarget152()
    {
        if (Script.Name != "Leashed" || _engine is not ILuaAiLeashedEngine jungle ||
            LuaAiHooks150.For(_engine).FindTargetNearPosition is not { } find) return;

        double Global(string name) => _state.GetGlobal(name).ToNumber() ?? 0.0;
        void Script0(string name, params LuaValue[] args) => _state.CallGlobal(name, args);
        void StopRegen() => Script0("StopTimer", LuaValue.Of("TimerRegen"));

        void Engage(Entity target)
        {
            jungle.SetStateAndCloseToTarget(_unit, Attacking, target);
            jungle.SetRoamState(_unit, RoamHostile);
        }

        // OnTakeDamage and the first half of LeashedCallForHelp. Answers the enemy closest to the monster, or the attacker when none is
        // within the leash radius of it.
        Entity? TakeClosest(Entity? attacker)
        {
            var closest = find(_unit, _unit.Position, Global("LEASH_RADIUS")) ?? attacker;
            if (closest is null) return null;
            var state = State;
            var roam = jungle.GetRoamState(_unit);
            if (roam == RoamInactive)
            {
                if (state is Retreating or Taunted or Feared or Fleeing) return closest;
                StopRegen();
                Engage(closest);
                return closest;
            }
            if (roam != RoamHostile || state != Attacking || _engine.CurrentTarget(_unit) is not { } held) return closest;
            StopRegen();
            if (Distance(closest.Position, _unit.Position) + CloserTargetMargin152 >= Distance(held.Position, _unit.Position)) return closest;
            Engage(closest);
            // Each change of target counts as a leash replacement; past the threshold the monster goes home.
            var count = jungle.GetLeashCounter(_unit);
            jungle.SetLeashCounter(_unit, count + 1.0);
            if (count > LeashCounterThreshold152) Script0("Retreat");
            return closest;
        }

        bool Halted() => State == 0.0;

        _state.Register("OnTakeDamage", (_, args) =>
        {
            if (!Halted()) TakeClosest(UnitOf(args, 0));
            return Array.Empty<LuaValue>();
        });

        _state.Register("LeashedCallForHelp", (_, args) =>
        {
            if (Halted() || TakeClosest(UnitOf(args, 1)) is not { } closest || State != Retreating) return Array.Empty<LuaValue>();
            // A camp mate walking home turns back: for an enemy within the leash radius of the camp or, once it is back inside the
            // inner radius itself, for one within the wider releash radius.
            var enemyFromHome = Distance(closest.Position, jungle.GetMyLeashedPos(_unit));
            var count = jungle.GetLeashCounter(_unit);
            if (count >= LeashCounterThreshold152) return Array.Empty<LuaValue>();
            if (enemyFromHome > Global("LEASH_RADIUS") &&
                !(jungle.GetDistToLeashedPos(_unit) <= Global("INNER_RELEASH_RADIUS") && enemyFromHome <= Global("RELEASH_RADIUS")))
                return Array.Empty<LuaValue>();
            jungle.SetLeashCounter(_unit, count + 1.0);
            StopRegen();
            Engage(closest);
            return Array.Empty<LuaValue>();
        });

        // The target is lost: the enemy closest to the camp, whether it hit the monster or not (1.0.0.150: among those that did).
        _state.Register("FindNewTarget", (_, _) =>
        {
            if (Halted() || jungle.GetRoamState(_unit) is RoamInactive or RoamRunInFear || State == Retreating) return Array.Empty<LuaValue>();
            if (find(_unit, jungle.GetMyLeashedPos(_unit), Global("LEASH_RADIUS")) is { } next)
            {
                StopRegen();
                jungle.SetStateAndCloseToTarget(_unit, Attacking, next);
                return Array.Empty<LuaValue>();
            }
            Script0("ResetAndStartTimer", LuaValue.Of("TimerRegen"));
            Script0("Retreat");
            return Array.Empty<LuaValue>();
        });

        // The leash. Only the count of replacements differs from the 1.0.0.150 callback.
        _state.Register("TimerRetreat", (_, _) =>
        {
            if (jungle.GetRoamState(_unit) is RoamInactive or RoamRunInFear || Halted()) return Array.Empty<LuaValue>();
            // The callback reads the state once: a retreat it starts is looked at on the next run.
            var retreating = State == Retreating;
            var radius = Global("LEASH_RADIUS");
            var fromHome = jungle.GetDistToLeashedPos(_unit);
            var targetFromHome = _engine.CurrentTarget(_unit) is { } target
                ? Distance(target.Position, jungle.GetMyLeashedPos(_unit)) : radius + 1.0;
            var count = jungle.GetLeashCounter(_unit);
            if (fromHome > Global("LEASH_PROTECTION_RADIUS") && fromHome < radius && targetFromHome > radius && !retreating &&
                count < LeashCounterThreshold152)
            {
                Script0("FindNewTarget");
                if (_engine.CurrentTarget(_unit) is not null) jungle.SetLeashCounter(_unit, count + 1.0);
            }
            else if (fromHome > radius && !retreating)
            {
                Script0("ResetAndStartTimer", LuaValue.Of("TimerRegen"));
                Script0("Retreat");
            }
            if (!retreating || !(jungle.IsMovementStopped(_unit) || _state.CallGlobal("GetAmImmovable")[0].Truthy))
                return Array.Empty<LuaValue>();
            Script0(jungle.GetDistToRetreat(_unit) < 100.0 ? "OnStoppedMoving" : "Retreat");
            return Array.Empty<LuaValue>();
        });
    }
}

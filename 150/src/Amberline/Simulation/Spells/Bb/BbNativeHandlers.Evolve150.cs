using Amberline.Scripting.BuildingBlocks.Runtime;
using Amberline.Core;

namespace Amberline.Simulation.Spells.Bb;

/// <summary>
/// NOT RETAIL, patch 150: spell evolution for the scripts written for Amberline (Kha'Zix). The 1.0.0.150 client ships no evolution
/// code (its luaobj carry no game blocks); the engine keeps the points and the evolved slots (<see cref="Entity.EvolvePoints"/>,
/// <see cref="Entity.EvolveFlags"/>), spends a point on the client's evolve request (<see cref="SpellSystem.Evolve"/>) and replicates both.
/// A script grants the points and reads the evolved slots with these two natives.
/// </summary>
internal sealed partial class BbNativeHandlers
{
    private static readonly HashSet<string> Evolve150Bound = new(StringComparer.Ordinal) { "BBAddEvolvePoints", "BBIsSpellEvolved", "BBSetAttackSlots150" };

    private bool ExecuteEvolve150(BbCall call)
    {
        switch (call.Function)
        {
            case "BBAddEvolvePoints": AddEvolvePoints(call); return true;
            case "BBIsSpellEvolved": IsSpellEvolved(call); return true;
            case "BBSetAttackSlots150": SetAttackSlots150(call); return true;
            default: return false;
        }
    }

    /// <summary><c>BBAddEvolvePoints</c>: Target (<c>TargetVar</c>), <c>Delta</c> (<c>Delta</c>/<c>DeltaVar</c>, default 1). Heroes only; never below 0.</summary>
    private void AddEvolvePoints(BbCall call)
    {
        if (Unit(call, "TargetVar") is not { UnitType: UnitType.Hero } hero) return;
        var delta = call.Has("Delta") || call.Has("DeltaVar") ? (int)Sum(call, "Delta") : 1;
        Spells.AddEvolvePoints(hero, delta);
    }

    /// <summary><c>BBIsSpellEvolved</c>: <c>DestVar</c> (in <c>DestVarTable</c>) = whether the champion slot <c>SpellSlot</c> (0-3) of Target is evolved.</summary>
    private void IsSpellEvolved(BbCall call)
    {
        var evolved = Unit(call, "TargetVar") is { } unit && unit.IsEvolved((int)Sum(call, "SpellSlot"));
        call.Table("DestVarTable", create: true)[call.Value("DestVar")] = evolved;
    }

    /// <summary>
    /// NOT RETAIL <c>BBSetAttackSlots150</c>: Target (<c>TargetVar</c>) swings in attack slots <c>Slot1</c> and <c>Slot2</c> (server numbering,
    /// <see cref="Entity.AttackSlots150"/>) and crits in <c>CritSlot</c>; <c>MissileSpellName</c>, when given, is the attack spell whose missile
    /// speed the swings fly at (its CastType 1-3, as BBOverrideAutoAttack reads it), else the character's own. <c>Clear</c> true goes back to
    /// the character's own slots.
    /// </summary>
    private void SetAttackSlots150(BbCall call)
    {
        if (Unit(call, "TargetVar") is not { } unit) return;
        if (Flag(call, "Clear", false))
        {
            unit.AttackSlots150 = null;
            unit.MissileSpeed = AttackMissileSpeed(unit);
            return;
        }
        var first = (int)Sum(call, "Slot1");
        var second = call.Has("Slot2") || call.Has("Slot2Var") ? (int)Sum(call, "Slot2") : first;
        var crit = call.Has("CritSlot") || call.Has("CritSlotVar") ? (int)Sum(call, "CritSlot") : 4;
        unit.AttackSlots150 = new AttackSlotChoice150(first == second ? [first] : [first, second], crit);
        if (call.Value("MissileSpellName") is string name)
        {
            var spell = Spells.Data.Spell(name);
            unit.MissileSpeed = BbChampionModule.CastType(spell) is 1 or 2 or 3 ? spell.MissileSpeed : 0.0;
        }
        else unit.MissileSpeed = AttackMissileSpeed(unit);
    }
}

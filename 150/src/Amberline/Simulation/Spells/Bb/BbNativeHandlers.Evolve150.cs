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
    private static readonly HashSet<string> Evolve150Bound = new(StringComparer.Ordinal) { "BBAddEvolvePoints", "BBIsSpellEvolved" };

    private bool ExecuteEvolve150(BbCall call)
    {
        switch (call.Function)
        {
            case "BBAddEvolvePoints": AddEvolvePoints(call); return true;
            case "BBIsSpellEvolved": IsSpellEvolved(call); return true;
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
}

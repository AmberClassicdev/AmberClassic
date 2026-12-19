using Amberline.Scripting.BuildingBlocks.Runtime;

namespace Amberline.Simulation.Spells.Bb;

/// <summary>
/// NOT RETAIL: natives only the scripts written for Amberline call (150/scripts). The shipped scripts carry their numbers as literals; a script
/// written for Amberline reads them from the player's own spell data at run time instead, so no number of the client's files is copied into it.
/// </summary>
internal sealed partial class BbNativeHandlers
{
    private static readonly HashSet<string> Authored150Bound = new(StringComparer.Ordinal) { "BBGetSpellEffect", "BBGetSpellCoefficient" };

    private bool ExecuteAuthored150(BbCall call)
    {
        switch (call.Function)
        {
            case "BBGetSpellEffect": GetSpellEffect(call); return true;
            case "BBGetSpellCoefficient": GetSpellCoefficient(call); return true;
            default: return false;
        }
    }

    /// <summary>
    /// <c>BBGetSpellEffect</c> with <c>DataField</c> (<c>CastRadius</c>, <c>CastRange</c>, <c>LineWidth</c>, <c>Coefficient</c> ...): that number of the
    /// spell's <c>SpellData</c> section instead of an effect amount (0 when absent or not a number).
    /// <para>
    /// Without <c>DataField</c>, <c>DestVar</c> (in <c>DestVarTable</c>) = <c>SpellData*Effect&lt;Effect&gt;Level&lt;level&gt;Amount</c> of the spell
    /// <c>SpellName</c> (default: the running script's), at the level <c>Level</c> (the shared number getter: <c>Level</c>, <c>LevelVar</c>), else the
    /// scope's level, else 1. A level past the spell's last rank reads the last rank; an effect the spell lacks reads 0.
    /// </para>
    /// </summary>
    private void GetSpellEffect(BbCall call)
    {
        var name = call.Value("SpellName") as string ?? _host.Frame.ScriptName;
        var effect = (int)Sum(call, "Effect");
        var level = call.Has("Level") || call.Has("LevelVar") ? (int)Sum(call, "Level") : call.Scope.Level is { } scoped ? (int)scoped : 1;
        var amount = 0.0;
        if (call.Value("DataField") is string field)
        {
            if (Spells.Data.HasSpell(name) &&
                Spells.Data.Spell(name).Raw.TryGetValue(Amberline.Data.InibinReader.KeyHash("SpellData*" + field), out var value) && value.IsNumeric)
                amount = value.AsDouble();
        }
        else if (Spells.Data.HasSpell(name))
        {
            // Read from the raw section, not SpellData.Effects: Effects keeps ManaCost's rank count, which is 0 for a spell with no mana cost
            // (every Katarina spell), and drops an effect whose padded ranks are missing (KatarinaR's Effect1 has three). The highest rank at or
            // below the level that holds a number wins; the compiler pads unused ranks with a boolean, which is not a number.
            var raw = Spells.Data.Spell(name).Raw;
            for (var rank = Math.Clamp(level, 1, 6); rank >= 1; rank--)
            {
                if (!raw.TryGetValue(Amberline.Data.InibinReader.KeyHash($"SpellData*Effect{effect}Level{rank}Amount"), out var value)) continue;
                if (value.IsNumeric) { amount = value.AsDouble(); break; }
                if (value.Kind == Amberline.Data.InibinValueKind.String && Amberline.Data.InibinValue.TryAtofPrefix(value.AsString(), out var prefix))
                {
                    amount = prefix;
                    break;
                }
            }
        }
        call.Table("DestVarTable", create: true)[call.Value("DestVar")] = amount;
    }

    /// <summary>
    /// <c>BBGetSpellCoefficient</c>: <c>DestVar</c> (in <c>DestVarTable</c>) = <c>SpellData*Coefficient</c> (<c>Coefficient = 1</c>, the default) or
    /// <c>SpellData*Coefficient2</c> (<c>Coefficient = 2</c>) of the spell <c>SpellName</c> (default: the running script's); 0 for a spell with no data.
    /// </summary>
    private void GetSpellCoefficient(BbCall call)
    {
        var name = call.Value("SpellName") as string ?? _host.Frame.ScriptName;
        var which = call.Has("Coefficient") ? (int)Sum(call, "Coefficient") : 1;
        var amount = 0.0;
        if (Spells.Data.HasSpell(name))
        {
            var spell = Spells.Data.Spell(name);
            amount = which == 2 ? spell.Coefficient2 : spell.Coefficient;
        }
        call.Table("DestVarTable", create: true)[call.Value("DestVar")] = amount;
    }
}

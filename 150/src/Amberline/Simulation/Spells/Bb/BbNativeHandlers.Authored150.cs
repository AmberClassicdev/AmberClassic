using Amberline.Scripting.BuildingBlocks.Runtime;

namespace Amberline.Simulation.Spells.Bb;

/// <summary>
/// NOT RETAIL: natives only the scripts written for Amberline call (150/scripts). The shipped scripts carry their numbers as literals; a script
/// written for Amberline reads them from the player's own spell data at run time instead, so no number of the client's files is copied into it.
/// </summary>
internal sealed partial class BbNativeHandlers
{
    private static readonly HashSet<string> Authored150Bound = new(StringComparer.Ordinal) { "BBGetSpellEffect", "BBGetSpellCoefficient", "BBTurnLineMissile", "BBGetAttackTarget" };

    private bool ExecuteAuthored150(BbCall call)
    {
        switch (call.Function)
        {
            case "BBGetSpellEffect": GetSpellEffect(call); return true;
            case "BBGetSpellCoefficient": GetSpellCoefficient(call); return true;
            case "BBTurnLineMissile": TurnLineMissile(call); return true;
            case "BBGetAttackTarget": GetAttackTarget(call); return true;
            default: return false;
        }
    }

    /// <summary>
    /// <c>BBGetAttackTarget</c>: <c>DestVar</c> (in <c>DestVarTable</c>) = the live unit <c>UnitVar</c> is ordered to attack, else <c>Nothing</c>. Rengar's
    /// Unseen Predator (150/scripts) leaps at the target of an attack order he gives from the brush, before he is in range; the shipped scripts
    /// have no getter for that order.
    /// </summary>
    private void GetAttackTarget(BbCall call)
    {
        var unit = Unit(call, "UnitVar");
        var target = unit?.AttackTarget is { } id ? Spells.World.Get(id) : null;
        StoreOut(call, "Dest", target is { Alive: true } ? target : BbScope.NothingUnit);
    }

    /// <summary>
    /// <c>BBGetSpellEffect</c> with <c>DataField</c> (<c>CastRadius</c>, <c>CastRange</c>, <c>LineWidth</c>, <c>Coefficient</c> ...): that number of the
    /// spell's <c>SpellData</c> section instead of an effect amount (0 when absent or not a number); with <c>DataFieldByLevel = true</c>, the
    /// field of the level (<c>Cooldown3</c>) when the data has it.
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
            // DataFieldByLevel = true reads the field of the level first (Cooldown3, ManaCost3, CastRange3), then the plain field.
            if (Spells.Data.HasSpell(name))
            {
                var raw = Spells.Data.Spell(name).Raw;
                foreach (var key in call.Value("DataFieldByLevel") is true ? new[] { field + Math.Max(level, 1), field } : new[] { field })
                    if (raw.TryGetValue(Amberline.Data.InibinReader.KeyHash("SpellData*" + key), out var value) && value.IsNumeric)
                    {
                        amount = value.AsDouble();
                        break;
                    }
            }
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

    /// <summary>
    /// <c>BBTurnLineMissile</c> (<c>MissileID</c>/<c>MissileIDVar</c>, as <c>BBDestroyMissile</c>): a line missile whose spell has
    /// <c>LineMissileBounces</c> turns back toward its caster at its next step, as it does at the end of its range (the hit list is emptied).
    /// Draven's Whirling Death turns on the first champion it strikes or on the recast; the shipped scripts have no native for it (the
    /// 1.0.0.150 client's DravenR and DravenRCast carry no code). A missile that is gone, already returning or not a line is left as it is.
    /// </summary>
    private void TurnLineMissile(BbCall call)
    {
        var id = IdParam(call, "MissileID");
        if (id != 0 && _host.Router.Missiles.Find(id) is { } missile) missile.RequestTurn();
    }
}

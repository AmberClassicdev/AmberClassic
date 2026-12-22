using Amberline.Network.Protocol;
using Amberline.Scripting.BuildingBlocks.Runtime;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Simulation.Spells;

public sealed partial class SpellSystem
{
    /// <summary>
    /// Patch 150 (NOT RETAIL): a press of a charged spell (<c>SpellData*UseChargeChanneling</c>, Varus's Piercing Arrow) clears the release of
    /// an earlier charge here, when the press arrives, and not when the cast starts. A key let go quickly (within the cast's windup, about
    /// 0.2 s, or while an attack's windup holds the cast) sends its release before the charge buff exists; the script used to clear the
    /// release when the cast started, so that release was lost and the bow stayed drawn until the hold ran out (the project owner, 0.1.17: "le Q de
    /// Varus reste bloqué parfois même après relâchement"). A press while a charge already runs changes nothing.
    /// A press held behind another spell's windup is noted when it arrives (the dispatcher's hold) and not again when it goes off
    /// (<see cref="ReplayingHeldPress"/>): the key may have been let go in between, and clearing that release left
    /// the bow drawn (0.1.28, Q pressed during Hail of Arrows' windup and let go before its cast frame).
    /// </summary>
    internal void NoteChargePress(Core.Entity hero, int slot)
    {
        if (ReplayingHeldPress || slot >= ChampionSlotCount || _championDispatcher.FindModule(hero.ChampionName) is not BbChampionModule module) return;
        if (ChargedSpell(hero, slot) is null) return;
        var vars = module.CharVars(hero);
        if (vars["Charging"] is 1.0) return;
        vars["ChargeReleased"] = 0.0;
    }

    /// <summary>
    /// Whether the unit holds a charged shot (the buff named after its charged spell). It casts none of its other spells meanwhile: in 408 charges of
    /// Varus in the 1.0.0.151 and 152 replays Riot's servers answered no champion spell before the release (one Flash went off), and the first spell
    /// after it came 0.47 s later at the earliest, so the press is dropped, not kept. A cast answered inside would also make the 1.0.0.150 client drop the charge
    /// without sending the release (0x837e20 tests that the active cast is still the charged spell).
    /// </summary>
    private bool HoldsCharge(Core.Entity hero)
    {
        for (var slot = 0; slot < ChampionSlotCount; slot++)
            if (ChargedSpell(hero, slot) is { } name && hero.Buffs.Any(buff => string.Equals(buff.Name, name, StringComparison.OrdinalIgnoreCase))) return true;
        return false;
    }

    // The name of the slot's spell when its record is a charged one (SpellData*UseChargeChanneling).
    private string? ChargedSpell(Core.Entity hero, int slot)
    {
        var name = _championDispatcher.SpellName(hero, slot);
        if (string.IsNullOrEmpty(name) || !_data.HasSpell(name)) return null;
        return _data.Spell(name).Raw.TryGetValue(Amberline.Data.InibinReader.KeyHash("SpellData*UseChargeChanneling"), out var value) &&
            value.AsClientNumber() != 0 ? name : null;
    }

    /// <summary>True while the dispatcher handles, for the second time, a press it held behind a windup (<see cref="NoteChargePress"/>).</summary>
    internal bool ReplayingHeldPress { get; set; }

    /// <summary>
    /// Patch 150 (NOT RETAIL: no server source for it): a charged-cast update (<see cref="ChargePackets"/>) is handed to the hero's
    /// character scripts as <c>CharVars</c> entries, which the charging spell's buff reads: <c>ChargePosition</c> (an x, y, z table),
    /// <c>ChargeSlot</c>, and <c>ChargeReleased</c> (1 once a release arrives; the spell resets it when the charge starts). An aim
    /// update while the spell's <c>CharVars.Charging</c> is not 1 starts the cast first. A hero without a BuildingBlocks module ignores it.
    /// </summary>
    public bool UpdateCharge(Core.Entity hero, ChargePackets.ChargeUpdate update)
    {
        ArgumentNullException.ThrowIfNull(hero);
        if (update.Summoner || update.Slot >= ChampionSlotCount) return false;
        if (_championDispatcher.FindModule(hero.ChampionName) is not BbChampionModule module) return false;
        var vars = module.CharVars(hero);
        // Whether the press that starts the charge also sends a cast request (0xA3) is not settled from the executable. If an aim
        // update comes while no charge runs (the spell sets CharVars.Charging), it starts the cast itself; when the request did come,
        // the charge already runs and this does nothing. After the shot the slot is on cooldown, so a late update starts nothing.
        if (!update.Released && vars["Charging"] is not 1.0)
        {
            var at = new Core.Position3(update.X, update.Y, update.Z);
            if (HandleCastRequest(hero, new Core.SpellCastRequest(update.Slot, false, at, at, 0), CurrentTime)) vars["Charging"] = 1.0;
        }
        vars["ChargePosition"] = BbTable.Point(update.X, update.Y, update.Z);
        vars["ChargeSlot"] = (double)update.Slot;
        if (update.Released) vars["ChargeReleased"] = 1.0;
        return true;
    }
}

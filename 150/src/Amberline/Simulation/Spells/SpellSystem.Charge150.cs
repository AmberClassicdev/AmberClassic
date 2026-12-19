using Amberline.Network.Protocol;
using Amberline.Scripting.BuildingBlocks.Runtime;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Simulation.Spells;

public sealed partial class SpellSystem
{
    /// <summary>
    /// Patch 150 (NOT RETAIL: no server source for it): a charged-cast update (<see cref="ChargePackets"/>) is handed to the hero's
    /// character scripts as <c>CharVars</c> entries, which the charging spell's buff reads: <c>ChargePosition</c> (an x, y, z table),
    /// <c>ChargeSlot</c>, and <c>ChargeReleased</c> (1 once a release arrives; the spell resets it when the charge starts). A hero
    /// without a BuildingBlocks module ignores it.
    /// </summary>
    public bool UpdateCharge(Core.Entity hero, ChargePackets.ChargeUpdate update)
    {
        ArgumentNullException.ThrowIfNull(hero);
        if (update.Summoner || update.Slot >= ChampionSlotCount) return false;
        if (_championDispatcher.FindModule(hero.ChampionName) is not BbChampionModule module) return false;
        var vars = module.CharVars(hero);
        vars["ChargePosition"] = BbTable.Point(update.X, update.Y, update.Z);
        vars["ChargeSlot"] = (double)update.Slot;
        if (update.Released) vars["ChargeReleased"] = 1.0;
        return true;
    }
}

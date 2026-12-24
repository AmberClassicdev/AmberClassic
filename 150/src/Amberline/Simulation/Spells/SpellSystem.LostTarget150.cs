using Amberline.Core;

namespace Amberline.Simulation.Spells;

public sealed partial class SpellSystem
{
    /// <summary>
    /// 1.0.0.150: a champion's windup that lost its target is over for the hero too, not only for the spell. The client keeps a
    /// CantCancelWhileWindingUp spell until its own cast frame unless it is told to stop, and the server kept the window of the dropped cast:
    /// Garen's R on a target that died 0.13 s into it held every order to 0.53 s and the idle attacks to 1.74 s. Riot's servers sent the stop
    /// (<c>CombatPackets.LostTargetStop</c>) and the hero's next route came from 26 ms after it, 22 times out of 83 before the cast frame the
    /// spell would have had. The order the cast had postponed is handed back at the same moment, as at a cast frame.
    /// </summary>
    internal void StopLostTargetCast(Entity hero, bool atCastFrame)
    {
        if (_effects.IsReferenceReady(hero)) _effects.SendLostTargetStop(hero, atCastFrame);
        hero.CastWindupRemaining = Math.Min(hero.CastWindupRemaining, 0.0);
        SpellWindup.End(hero);
        StopCastGesture(hero);
        _heroOrders?.HoldIdleAttacks(hero, 0.0);
        if (hero.CastPostponedOrder is not null) PostponedHeroOrders.PostponeForCast(this, hero, 0.0, _time);
    }
}

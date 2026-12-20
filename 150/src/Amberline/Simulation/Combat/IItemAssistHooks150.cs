using Amberline.Core;

namespace Amberline.Simulation.Combat;

/// <summary>
/// 1.0.0.150: the item assist hook with the unit that took the kill. The scripts' <c>ItemOnAssist</c> sees it as <c>Attacker</c>
/// (Riot's 151 replays: Overlord's Bloodmail on an assist is the killer's buff, on a kill the holder's). The shared
/// <see cref="ICombatHooks.OnItemAssist(Entity, Entity)"/> keeps the holder there.
/// </summary>
public interface IItemAssistHooks150
{
    void OnItemAssist(Entity hero, Entity victim, Entity? killer);
}

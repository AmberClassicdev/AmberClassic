using Amberline.Core;

namespace Amberline.Simulation.Combat;

/// <summary>
/// NOT RETAIL, patch 150: the attack slot of a swing, where a script chose the unit's slots (<see cref="Entity.AttackSlots150"/>); otherwise
/// <see cref="CombatRules.AttackSlot"/>. A miss or a dodge keeps the shared rule (150 plays it as the base attack). A normal swing takes the
/// script's slot at the character's animation index, wrapped over the script's list.
/// </summary>
public static class AttackSlots150
{
    public static int Slot(Entity attacker, BasicAttackOutcome outcome, int animationIndex)
    {
        if (attacker.AttackSlots150 is not { Normal.Length: > 0 } choice) return CombatRules.AttackSlot(outcome, animationIndex);
        return outcome switch
        {
            BasicAttackOutcome.Critical => choice.Critical,
            BasicAttackOutcome.Miss or BasicAttackOutcome.Dodge => CombatRules.AttackSlot(outcome, animationIndex),
            _ => choice.Normal[Math.Abs(animationIndex) % choice.Normal.Length],
        };
    }
}

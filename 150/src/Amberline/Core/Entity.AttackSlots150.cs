namespace Amberline.Core;

/// <summary>
/// NOT RETAIL, patch 150: the attack slots a script chose for the unit's basic attacks (BBSetAttackSlots150), in the server's attack slot
/// numbering (0 base, 1-3 ExtraAttack1-3, 4 CritAttack, 7-9 ExtraCritAttack1-3; Patch150Wire writes 7-9 as the 150 bytes 0x45-0x47).
/// Jayce's cannon plays ExtraAttack2/3 and ExtraCritAttack1 of his character data. The 1.0.0.150 client ignores SetAutocastSpellSlot -1, so
/// an auto-attack override cannot be taken back on its wire; the 0x0D slot byte needs no undo.
/// <c>MissileSpell</c>: the attack spell whose missile those swings fly (null: the character's own base attack). It is kept with the slots so
/// that the end of an attack override goes back to it: Jayce's cannon flies JayceRangedAttack, his character's base attack is the hammer's.
/// </summary>
public sealed record AttackSlotChoice150(int[] Normal, int Critical, string? MissileSpell = null);

public sealed partial class Entity
{
    /// <summary>NOT RETAIL, patch 150: the script's attack slots, or null for the character's own choice.</summary>
    public AttackSlotChoice150? AttackSlots150 { get; set; }

    /// <summary>
    /// NOT RETAIL, patch 150: the attack spell of a critical swing while a script overrides the attack (BBOverrideAutoAttack with
    /// CriticalSpellSlot), or null: the crit then swings as the override's own spell.
    /// </summary>
    public ScriptAttackOverride? CritAttackOverride150 { get; set; }

    /// <summary>
    /// Patch 150: the attack slot the current swing was sent with (<see cref="Simulation.Combat.CombatRules.AttackSlot"/>: 0-3 normal, 4
    /// critical, 5 miss, 6 dodge), or -1 for a swing sent as the cast of a script's attack override. The launch hooks read it as AttackSlot.
    /// </summary>
    public int SwingSlot150 { get; set; }
}

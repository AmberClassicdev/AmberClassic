-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Devastating Charge's attack (ExtraSpell2, armed by HecarimRampSpeed): one basic attack's damage. HecarimRampSpeed's hit hook adds the
-- charge's damage, the knockback and the stun to it.
TargetExecuteBuildingBlocks = {
  { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "Damage" } },
  { Function = BBApplyDamage, Params = { TargetVar = "Target", AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", Damage = 0, DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_ATTACK, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
}

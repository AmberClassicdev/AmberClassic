-- Nautilus: Titan's Wrath's back swing (ExtraSpell5, clip Attack_back), armed by NautilusPassive. NOT RETAIL: written for Amberline.
-- One basic attack's damage; the stagger and the wrath's burn are the hit hooks of NautilusPassive and NautilusPiercingGazeShield.
TargetExecuteBuildingBlocks = {
  { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "Damage" } },
  { Function = BBApplyDamage, Params = { TargetVar = "Target", AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", Damage = 0, DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_ATTACK, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
}

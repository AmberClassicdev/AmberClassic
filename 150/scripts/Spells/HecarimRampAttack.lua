-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Devastating Charge's attack (ExtraSpell2, armed by HecarimRampSpeed): the hit carries the charge's damage alone, which HecarimRampSpeed's
-- hit hook sets, with the knockback and the stun. Riot's 1.0.0.151 traffic (150/replays/151, 122 hits): one damage packet per hit, the
-- charge's damage only (39 on a Garen at 4 min, 121 on a monster), no basic attack's damage beside it.
TargetExecuteBuildingBlocks = {
  { Function = BBApplyDamage, Params = { TargetVar = "Target", AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", Damage = 0, DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_ATTACK, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = true } },
}

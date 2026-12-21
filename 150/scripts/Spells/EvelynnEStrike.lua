-- NOT RETAIL. Ravage's second strike (1.0.0.150), added by EvelynnE.lua on the unit struck: when it ends, Evelynn deals InstanceVars.Damage
-- (the first strike's amount, ability power included) as magic spell damage. Riot's 1.0.0.151 traffic sends the second 0x62 0.08 to 0.26 s
-- after the first (median 0.15), same amount and type: the unit's next pass (EvelynnE.lua). Internal: Riot never sends such a buff.
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "Damage", RequiredVarTable = "InstanceVars"}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD}, SubBlocks = {
    {Function = BBApplyDamage, Params = {AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Owner", Damage = 0,
      DamageVar = "Damage", DamageVarTable = "InstanceVars", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1,
      SpellDamageRatio = 0, PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
  }},
}

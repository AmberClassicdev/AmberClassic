-- Nautilus, Depth Charge: the shockwave reaching a unit on its path (see NautilusGrandLine.lua). NOT RETAIL: written for Amberline.
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Level", SrcVar = "Level", SrcVarTable = "InstanceVars" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "NautilusGrandLine", Effect = 1, LevelVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "NautilusGrandLine", DataField = "Coefficient" } },
  { Function = BBBreakSpellShields, Params = { TargetVar = "Owner" } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Owner", Damage = 0,
      DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
      SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Attacker", BuffName = "NautilusMinorKnockUp",
        BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 0.5,
        BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}

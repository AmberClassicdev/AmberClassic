-- Rengar, Savagery: the next attack (see RengarQ.lua). NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Level", RequiredVarTable = "InstanceVars" } },
}
BuffOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Dodge, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBGetSpellEffect, Params = { DestVar = "Bonus", SpellName = "RengarQ", Effect = 1, LevelVar = "Level", LevelVarTable = "InstanceVars" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "RengarQ", Effect = 2, LevelVar = "Level", LevelVarTable = "InstanceVars" } },
      { Function = BBMath, Params = { Src1Var = "Ratio", Src1Value = 0, Src2Value = 0.01, DestVar = "Ratio", MathOp = MO_MULTIPLY } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Speed", SpellName = "RengarQ", Effect = 3, LevelVar = "Level", LevelVarTable = "InstanceVars" } },
      { Function = BBMath, Params = { Src1Var = "Speed", Src1Value = 0, Src2Value = 0.01, DestVar = "Speed", DestVarTable = "NextBuffVars", MathOp = MO_MULTIPLY } },
      { Function = BBIf, Params = { Src1Var = "Empowered", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Ratio", SrcValue = 2 } },
        { Function = BBMath, Params = { Src1Var = "Speed", Src1VarTable = "NextBuffVars", Src1Value = 0, Src2Value = 2, DestVar = "Speed",
            DestVarTable = "NextBuffVars", MathOp = MO_MULTIPLY } },
      } },
      { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "AttackDamage" } },
      { Function = BBMath, Params = { Src1Var = "AttackDamage", Src2Var = "Ratio", Src1Value = 0, Src2Value = 0, DestVar = "Extra", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "Extra", Src2Var = "Bonus", Src1Value = 0, Src2Value = 0, DestVar = "Extra", MathOp = MO_ADD } },
      { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0,
          DamageVar = "Extra", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
          PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarQBuffBonus", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
          TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
      { Function = BBIf, Params = { Src1Var = "Empowered", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBIncPAR, Params = { TargetVar = "Owner", Delta = 1, PARType = PAR_OTHER } },
      } },
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
  } },
}

-- NOT RETAIL. Locket of the Iron Solari's shield (1.0.0.150): InstanceVars.Shield, set by IronStylus, absorbs damage of any type for its
-- 5 seconds or until spent, the way the written Agony's Embrace shield does. The shield effect goes on the allies only: the holder has
-- the cast's IronStylus_cas (Riot's replays, 151: IronStylus_buf never on the caster).
OnPreDamagePriority = 3
DoOnPreDamageInExpirationOrder = true
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Shield", RequiredVarTable = "InstanceVars" } },
  { Function = BBIncreaseShield, Params = { UnitVar = "Owner", AmountVar = "Shield", AmountVarTable = "InstanceVars", Amount = 0, MagicShield = true, PhysicalShield = true } },
  { Function = BBIf, Params = { Src1Var = "Attacker", Src2Var = "Owner", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "ironstylus_buf.troy", Flags = 0, EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
  { Function = BBIf, Params = { Src1Var = "Shield", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBRemoveShield, Params = { UnitVar = "Owner", AmountVar = "Shield", AmountVarTable = "InstanceVars", Amount = 0, MagicShield = true, PhysicalShield = true } },
  } },
}
BuffOnPreDamageBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Before", SrcVar = "Shield", SrcVarTable = "InstanceVars" } },
  { Function = BBIf, Params = { Src1Var = "Shield", Src1VarTable = "InstanceVars", Src2Var = "DamageAmount", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Shield", Src1VarTable = "InstanceVars", Src2Var = "DamageAmount", Src1Value = 0, Src2Value = 0, DestVar = "Shield", DestVarTable = "InstanceVars", MathOp = MO_SUBTRACT } },
    { Function = BBSetVarInTable, Params = { DestVar = "DamageAmount", SrcValue = 0 } },
    { Function = BBMath, Params = { Src1Var = "Before", Src2Var = "Shield", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0, DestVar = "Used", MathOp = MO_SUBTRACT } },
    { Function = BBReduceShield, Params = { UnitVar = "Owner", AmountVar = "Used", Amount = 0, MagicShield = true, PhysicalShield = true } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "DamageAmount", Src2Var = "Shield", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0, DestVar = "DamageAmount", MathOp = MO_SUBTRACT } },
    { Function = BBSetVarInTable, Params = { DestVar = "Shield", DestVarTable = "InstanceVars", SrcValue = 0 } },
    { Function = BBReduceShield, Params = { UnitVar = "Owner", AmountVar = "Before", Amount = 0, MagicShield = true, PhysicalShield = true } },
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
}

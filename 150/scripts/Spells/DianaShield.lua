-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Pale Cascade's shield: InstanceVars.ShieldAmount, removed when it is spent or the buff ends.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "ShieldAmount", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Refreshed", RequiredVarTable = "InstanceVars" } },
  -- The shield put back by the third orb shows diana_w_shield_refreshed.troy alone (DianaOrbsMissile): Riot's server took the first effect away
  -- and did not send it again (1.0.0.150 and 1.0.0.151 replays, 322 casts of 323).
  { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Refreshed", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "diana_w_shield.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
  } },
  { Function = BBIncreaseShield, Params = { UnitVar = "Owner", AmountVar = "ShieldAmount", AmountVarTable = "InstanceVars", Amount = 0, MagicShield = true, PhysicalShield = true } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "RefreshFx", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
  { Function = BBRemoveShield, Params = { UnitVar = "Owner", AmountVar = "ShieldAmount", AmountVarTable = "InstanceVars", Amount = 0, MagicShield = true, PhysicalShield = true } },
}
BuffOnPreDamageBuildingBlocks = {
  { Function = BBMath, Params = { Src1Var = "DamageAmount", Src1Value = 0, Src2Var = "ShieldAmount", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_MIN, DestVar = "Absorbed" } },
  { Function = BBMath, Params = { Src1Var = "ShieldAmount", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Var = "Absorbed", Src2Value = 0, MathOp = MO_SUBTRACT, DestVarTable = "InstanceVars", DestVar = "ShieldAmount" } },
  { Function = BBMath, Params = { Src1Var = "DamageAmount", Src1Value = 0, Src2Var = "Absorbed", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "DamageAmount" } },
  { Function = BBReduceShield, Params = { UnitVar = "Owner", AmountVar = "Absorbed", Amount = 0, MagicShield = true, PhysicalShield = true } },
  { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "ShieldAmount", Value2 = 0, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
}

-- Syndra, Scatter the Weak: a Dark Sphere being pushed (see SyndraE.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The sphere flies to InstanceVars.PushEnd with its trail (Syndra_E_trail, Syndra_E5_trail at rank 5: SyndraEMissile's stub preloads
-- both). SyndraEMissile, cast along the same path at the same speed, stuns what it meets while this buff is near (SyndraEMissile.lua).
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "PushEnd", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "PushSpeed", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Level", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "TeamID", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "PushEnd", SrcVar = "PushEnd", SrcVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "TeamID", SrcVar = "TeamID", SrcVarTable = "InstanceVars" } },
  { Function = BBIf, Params = { Src1Var = "Level", Src1VarTable = "InstanceVars", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Syndra_E5_trail.troy", Flags = 0, EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false,
        FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Syndra_E_trail.troy", Flags = 0, EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false,
        FacesTarget = false } },
  } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "PushEnd", Speed = 0, SpeedVar = "PushSpeed", SpeedVarTable = "InstanceVars",
      Gravity = 0, MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER,
      MovementOrdersFacing = KEEP_CURRENT_FACING, IdealDistance = 0 } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars" } },
}

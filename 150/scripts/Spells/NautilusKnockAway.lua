-- Nautilus, Depth Charge: an enemy near the target when the charge erupts (see NautilusGrandLineHit.lua), thrown straight away from the target
-- (Center). No move, attack or cast. The throw is Riot's 0x61 in 7 of 7 throws of the 1.0.0.146, 151 and 152 replays: 122 to 126 units, counted from
-- the position the packet itself gives, at 165 to 167 with gravity 20.
-- The two effects are Tristana's: the 150 stub of this buff preloads them and Riot's server sends both with it (5 of 5), the first at root.
-- NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Center", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Center", SrcVar = "Center", SrcVarTable = "InstanceVars" } },
  { Function = BBDistanceBetweenObjectAndPoint, Params = { DestVar = "Reach", ObjectVar = "Owner", PointVar = "Center" } },
  { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 125, MathOp = MO_ADD, DestVar = "Reach" } },
  { Function = BBMoveAway, Params = { UnitVar = "Owner", AwayFromVar = "Center", Distance = 0, DistanceVar = "Reach", Speed = 166, Gravity = 20, IdealDistance = 0, DistanceInner = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = KEEP_CURRENT_FACING } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "tristana_rocketJump_cas.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "root", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "tristana_rocketJump_unit_tar.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanCast } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
  { Function = BBApplyAssistMarker, Params = { Duration = 10, TargetVar = "Owner", SourceVar = "Attacker" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanCast } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanCast } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanMove } },
}

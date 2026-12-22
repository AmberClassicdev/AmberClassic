-- Nautilus, Dredge Line: when the pull ends the enemy is stunned 0.5 s and thrown back from Nautilus with its facing kept,
-- under nautilus_q_drag_impact.troy and NautilusQImpact.troy, the effects the 150 stubs of this buff and of NautilusAnchorDragRoot
-- preload (see NautilusAnchorDrag.lua). The throw is 150 units at 333 with gravity 15, as the 0x61 of Riot's 1.0.0.151 replays
-- (150/333, 150/334, 149/332, 151/336; RiotZed's 4.17 notes had 175 at 400).
-- NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanCast } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_Q_drag_impact.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "NautilusQImpact.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Attacker", PositionVar = "AwayPos" } },
  { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "AwayPos", DestVar = "Centre" } },
  { Function = BBMath, Params = { Src1Var = "Centre", Src1Value = 0, Src2Value = 150, MathOp = MO_ADD, DestVar = "Goal" } },
  { Function = BBMoveAway, Params = { UnitVar = "Owner", AwayFromVar = "Attacker", Distance = 0, DistanceVar = "Goal", Speed = 333, Gravity = 15, IdealDistance = 0, DistanceInner = 0, MovementType = FIRST_WALL_HIT, MovementOrdersType = POSTPONE_CURRENT_ORDER, MovementOrdersFacing = KEEP_CURRENT_FACING } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanCast } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanMove } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanCast } },
}

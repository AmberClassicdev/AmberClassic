-- Rengar, Unseen Predator: the leap (see RengarNewPassive.lua). NOT RETAIL: written for Amberline.
BuffName = nil
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Landing", RequiredVarTable = "InstanceVars" } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "Landing", TargetVarTable = "InstanceVars", Speed = 1500, Gravity = 10,
      MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = POSTPONE_CURRENT_ORDER,
      MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 600 } },
}
BuffOnMoveEndBuildingBlocks = {
  { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
}

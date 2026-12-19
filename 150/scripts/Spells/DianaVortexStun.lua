-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Moonfall's pull: the unit flies to Diana, then DianaArcSlow takes over.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "MoveSpeedMod", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "SlowDuration", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Attacker", PositionVar = "LandPos" } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "LandPos", Speed = 1500, Gravity = 0, IdealDistance = 0, MoveBackBy = 100, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "MoveSpeedMod", SrcVar = "MoveSpeedMod", SrcVarTable = "InstanceVars" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Attacker", BuffName = "DianaArcSlow", BuffAddType = BUFF_STACKS_AND_OVERLAPS, BuffType = BUFF_Slow, Duration = 0, DurationVar = "SlowDuration", DurationVarTable = "InstanceVars", MaxStack = 100, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
BuffOnMoveEndBuildingBlocks = {
  { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
}

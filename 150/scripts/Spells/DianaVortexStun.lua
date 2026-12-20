-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Moonfall's pull: the unit is drawn toward Diana, then DianaArcSlow takes over when the stun ends.
-- Riot's own 1.0.0.150 server (NA spectator replay 97b41d48, 29/10/2012, 9 Moonfalls, 25 pulled units): each unit was drawn in a straight
-- line toward Diana's centre until 100 from it (end 96-101 from the centre fitted on the pull lines, pulls of 35 to 312 units, no cap),
-- by a WaypointGroupWithSpeed at 400 units/s (395-405) with gravity 11, starting with the stun. The stun (0.5 s) left at the first buff
-- update after the pull ended, or after the cast for a unit already within 100 (0.13-0.16 s on), and DianaArcSlow came with its end.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "MoveSpeedMod", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "SlowDuration", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Attacker", PositionVar = "LandPos" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Release", DestVarTable = "InstanceVars", SrcValue = 0 } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
  -- Pull = distance - 100: the unit stops 100 from Diana's centre.
  { Function = BBDistanceBetweenObjectAndPoint, Params = { DestVar = "Distance", ObjectVar = "Owner", PointVar = "LandPos" } },
  { Function = BBMath, Params = { Src1Var = "Distance", Src1Value = 0, Src2Value = 100, DestVar = "Pull", MathOp = MO_SUBTRACT } },
  { Function = BBIf, Params = { Src1Var = "Pull", Value2 = 1, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Release", DestVarTable = "InstanceVars", SrcVar = "Now" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "LandPos", Speed = 400, Gravity = 11, IdealDistance = 0, MoveBackBy = 100,
        MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = KEEP_CURRENT_FACING } },
  } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBIf, Params = { Src1Var = "Release", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Now", Src2Var = "Release", Src2VarTable = "InstanceVars", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "MoveSpeedMod", SrcVar = "MoveSpeedMod", SrcVarTable = "InstanceVars" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Attacker", BuffName = "DianaArcSlow", BuffAddType = BUFF_STACKS_AND_OVERLAPS, BuffType = BUFF_Slow, Duration = 0, DurationVar = "SlowDuration", DurationVarTable = "InstanceVars", MaxStack = 100, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
BuffOnMoveEndBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Release", DestVarTable = "InstanceVars", SrcVar = "Now" } },
}

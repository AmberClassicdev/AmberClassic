-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Moonfall's pull: the unit is drawn toward Diana, then DianaArcSlow takes over when the stun ends.
-- Riot's own server (RiotZed 4.17, kit.diana.e-traffic / kit.diana.e-417, captured traffic): every enemy hit is stunned 0.5 s at most and
-- drawn min(150, distance - 100) toward Diana at about 455 units/s on an arc of gravity 50; the stun ends at the end of the pull, and a
-- unit already at her side (no pull) is let go 0.3 s on. NOT RETAIL: traffic of 2014, no 2012 figure (the 150 tooltip says only "draws in").
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "MoveSpeedMod", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "SlowDuration", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Attacker", PositionVar = "LandPos" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Release", DestVarTable = "InstanceVars", SrcValue = 0 } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
  -- Pull = min(150, distance - 100); the unit stops Distance - Pull short of Diana.
  { Function = BBDistanceBetweenObjectAndPoint, Params = { DestVar = "Distance", ObjectVar = "Owner", PointVar = "LandPos" } },
  { Function = BBMath, Params = { Src1Var = "Distance", Src1Value = 0, Src2Value = 100, DestVar = "Pull", MathOp = MO_SUBTRACT } },
  { Function = BBMath, Params = { Src1Var = "Pull", Src1Value = 0, Src2Value = 150, DestVar = "Pull", MathOp = MO_MIN } },
  { Function = BBIf, Params = { Src1Var = "Pull", Value2 = 1, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Value = 0.3, DestVar = "Release", DestVarTable = "InstanceVars", MathOp = MO_ADD } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Distance", Src1Value = 0, Src2Var = "Pull", Src2Value = 0, DestVar = "Short", MathOp = MO_SUBTRACT } },
    { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "LandPos", Speed = 455, Gravity = 50, IdealDistance = 0, MoveBackBy = 0, MoveBackByVar = "Short",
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
  { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
}

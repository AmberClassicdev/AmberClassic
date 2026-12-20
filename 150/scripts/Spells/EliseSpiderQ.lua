-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Venomous Bite's lunge (see EliseSpiderQCast and CharScriptElise's CharOnSpellCast); the target is the buff's caster. The bite is the cast's.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "TargetPos", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Started", SrcValue = 0 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  -- The dash goes out on the first update, so the cast's answer reaches the client before it. Reconstruction: the 4.14 traffic the RiotZed
  -- kit records starts the leap with the cast; the order of the two within one frame is not known.
  { Function = BBIf, Params = { Src1Var = "Started", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Started", SrcValue = 1 } },
    { Function = BBDistanceBetweenObjects, Params = { ObjectVar1 = "Owner", ObjectVar2 = "Attacker", DestVar = "Gap" } },
    { Function = BBIf, Params = { Src1Var = "Gap", Value2 = 65, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Close", SrcValue = 1 } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Close", SrcValue = 0 } },
      -- Elise keeps her facing: Riot's 1.0.0.150 servers send this leap (1200, gravity 10) with the keep-facing flag (34 of 34).
      { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "TargetPos", TargetVarTable = "InstanceVars", Speed = 1200, Gravity = 10, IdealDistance = 0, MoveBackBy = 65, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = KEEP_CURRENT_FACING } },
    } },
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 2500, Flags = "AffectFriends AffectMinions NotAffectSelf ", IteratorVar = "Pet" }, SubBlocks = {
      { Function = BBIfHasBuff, Params = { OwnerVar = "Pet", BuffName = "EliseSpiderlingStats", AttackerVar = "Owner" }, SubBlocks = {
        { Function = BBMove, Params = { UnitVar = "Pet", TargetVar = "TargetPos", TargetVarTable = "InstanceVars", Speed = 1200, Gravity = 10, IdealDistance = 0, MoveBackBy = 65, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION } },
      } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Close", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
}
BuffOnMoveEndBuildingBlocks = {
  { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
}

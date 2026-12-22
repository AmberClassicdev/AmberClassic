-- Syndra's run, on her passive's buff (CharScriptSyndra.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The 1.0.0.150 stub has no body. This one has the layout of the shipped SejuaniRunSpeed (1.0.0.132): the clip is changed only when its step
-- changes. The model has the clips Run, Run1 and Run2 in both skins.
-- Riot's servers (one 1.0.0.150 replay, two of 1.0.0.151): Run is named run at the start, run1 from a movement speed between 359 (the fastest
-- without it) and 375 (the slowest with it), run2 from one between 423.56 and 433.34, and back down the same way. In 5377 s of play the clip was
-- another than this script's for 11 s. The second step itself, 425, is not in the replays: it stands 50 above the first, as SejuaniRunSpeed's do.
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 0 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "MS" } },
  { Function = BBIf, Params = { Src1Var = "MS", Value2 = 425, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 3 } },
      { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "run2", OwnerVar = "Owner" } },
    } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "MS", Value2 = 375, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 2, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 2 } },
      { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "run1", OwnerVar = "Owner" } },
    } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 1 } },
      { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "run", OwnerVar = "Owner" } },
    } },
  } },
}

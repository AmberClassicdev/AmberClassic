-- Nautilus's run. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Hidden, on Nautilus for the whole game (CharScriptNautilus.lua). The 1.0.0.150 client preloads NautilusRunOverride and NautilusRunOverride2,
-- empty stubs; this body has the layout of the shipped SejuaniRunSpeed (1.0.0.132): the clip is changed only when its step changes.
-- Riot's servers (one replay of 1.0.0.151, one of 1.0.0.152): the plain Run at every steady speed up to 357, Run1 at 370 and 377.4, and Run2
-- at 489 (a haste over 370, both times it was seen; Run1 again as it ended). No steady speed was seen between those values: Run1 starts at
-- 360 here, and stays until the one speed that is known to have Run2.
-- Dredge Line holds Spell1_idle on his run (NautilusFacingFix.lua) and gives it back when it ends; the next pass sets the clip of his speed
-- again (0.03 to 0.26 s after it in the replays). PersistsThroughDeath is the stub's own.
PersistsThroughDeath = true
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 1 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "NautilusFacingFix" }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 0 } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "MS" } },
    { Function = BBIf, Params = { Src1Var = "MS", Value2 = 488.5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 3 } },
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Run2", OwnerVar = "Owner" } },
      } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "MS", Value2 = 360, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 2, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 2 } },
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Run1", OwnerVar = "Owner" } },
      } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 1 } },
        { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Run", OwnerVar = "Owner" } },
      } },
    } },
  } },
}

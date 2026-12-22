-- Rengar's run. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Hidden, on Rengar for the whole game (CharScriptRengar.lua). The 1.0.0.150 character script preloads RengarRunSpeed, an empty stub in the
-- client; this body has the layout of its shipped namesake SejuaniRunSpeed (1.0.0.132): the clip is changed only when its step changes.
-- Riot's servers (one 1.0.0.150 replay and eleven of 1.0.0.151): Run is replaced by run1_fast from 390 movement speed (2333 s at 381.1 without it,
-- 2626 s at 390 with it, and it goes as a haste fades from 397.75 to 388.5) and given back below. During Thrill of the Hunt RengarR.lua sets
-- Run2 whatever the speed; the first pass here after the hunt (0 to 0.26 s) sets the clip of his speed again.
PersistsThroughDeath = true
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 1 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "RengarR" }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 2 } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "MS" } },
    { Function = BBIf, Params = { Src1Var = "MS", Value2 = 390, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 3 } },
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "run1_fast", OwnerVar = "Owner" } },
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

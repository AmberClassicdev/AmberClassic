-- Ashe's run. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Hidden, on Ashe for the whole game (Patches/CharScriptAshe.lua). The 1.0.0.150 character script preloads AsheRunSpeed, an empty stub in the
-- client; this body has the layout of RengarRunSpeed.lua: the clip is changed only when its step changes.
-- Riot's servers (29 replays, three of them of 1.0.0.150, skins 0 to 5): Run is replaced by Run2 from 355 movement speed (still the plain
-- run at 354.65, both at 355.0) and by Run3 from 405 (still Run2 at 404.25), and given back below.
PersistsThroughDeath = true
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 1 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "MS" } },
  { Function = BBIf, Params = { Src1Var = "MS", Value2 = 405, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 3 } },
      { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Run3", OwnerVar = "Owner" } },
    } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "MS", Value2 = 355, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 2, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 2 } },
      { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Run2", OwnerVar = "Owner" } },
    } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 1 } },
      { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Run", OwnerVar = "Owner" } },
    } },
  } },
}

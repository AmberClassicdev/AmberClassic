-- Jayce's run. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Hidden, on Jayce for the whole game (CharScriptJayce.lua). The 1.0.0.150 character script preloads JayceRunSpeed, an empty stub in the client; this
-- body has the layout of the shipped SejuaniRunSpeed (1.0.0.132): the clip is changed only when its step changes.
-- Riot's servers (1.0.0.151 and 152 replays, two skins): the hammer runs with Run and, fast, Run_fast; the cannon with ranged_run and
-- ranged_run_fast. Fast is his speed, not a buff: never at 385.2 or below, always from 397.1 as a haste fades (and for minutes at 399, 402.8, 410.4).
-- 390 is a choice between the two. CharVars.RunAnim: 1 Run, 2 Run_fast, 3 ranged_run, 4 ranged_run_fast; the change to the hammer gives Run back in
-- its own frame (JayceStanceGtH.lua).
PersistsThroughDeath = true
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "CharVars", SrcValue = 1 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "MS" } },
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "JayceStanceGun" }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "MS", Value2 = 390, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "CharVars", Value2 = 4, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "CharVars", SrcValue = 4 } },
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "ranged_run_fast", OwnerVar = "Owner" } },
      } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "CharVars", Value2 = 3, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "CharVars", SrcValue = 3 } },
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "ranged_run", OwnerVar = "Owner" } },
      } },
    } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "MS", Value2 = 390, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "CharVars", Value2 = 2, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "CharVars", SrcValue = 2 } },
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Run_fast", OwnerVar = "Owner" } },
      } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "CharVars", SrcValue = 1 } },
        { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Run", OwnerVar = "Owner" } },
      } },
    } },
  } },
}

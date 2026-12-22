-- Fiora's fast attack. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Hidden, on Fiora for the whole game (CharScriptFiora.lua). The 1.0.0.150 character script preloads FioraRun, an empty stub in the client;
-- fiora_attack1_fast.anm is in the client.
-- Riot's servers (seven replays of 1.0.0.151 and 152, whose notes do not name Fiora): Attack1 is replaced by Attack1_fast while she has
-- FioraFlurry, set and given back up to 0.26 s after the buff comes and goes, so by a periodic pass and not by the buff itself.
PersistsThroughDeath = true
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "AttackAnim", DestVarTable = "InstanceVars", SrcValue = 1 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "FioraFlurry" }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "AttackAnim", Src1VarTable = "InstanceVars", Value2 = 2, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "AttackAnim", DestVarTable = "InstanceVars", SrcValue = 2 } },
      { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Attack1", OverrideAnim = "Attack1_fast", OwnerVar = "Owner" } },
    } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "AttackAnim", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "AttackAnim", DestVarTable = "InstanceVars", SrcValue = 1 } },
      { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Attack1", OwnerVar = "Owner" } },
    } },
  } },
}

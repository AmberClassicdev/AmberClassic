-- Lulu's run. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Hidden, on Lulu for the whole game (CharScriptLulu.lua). The 1.0.0.150 client ships LuluPassiveRun as an empty stub; this body has the layout of
-- the shipped SejuaniRunSpeed (1.0.0.132): the clip is changed only when its step changes.
-- Riot's servers (1.0.0.150 to 152 replays, three skins): Run is replaced by Run2 from 370 movement speed (362.83 for 427 s without it, 370 for
-- 2166 s with it) and given back below. While Whimsy is on her LuluWBuff.lua sets Run3 whatever the speed; the first pass here after it sets the
-- clip of her speed again (112 of 117 times straight from Run3 to Run2).
PersistsThroughDeath = true
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 1 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "LuluWBuff" }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 3 } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "MS" } },
    { Function = BBIf, Params = { Src1Var = "MS", Value2 = 370, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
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
  } },
}

-- Varus's run. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Hidden, on Varus for the whole game (CharScriptVarus.lua). The 1.0.0.150 character script preloads VarusRunSpeed, an empty stub in the
-- client; this body has the layout of its shipped namesake SejuaniRunSpeed (1.0.0.132): the clip is changed only when its step changes.
-- Riot's servers (two 1.0.0.151 replays, 75 min; Varus unchanged by 151's notes): Run is named Run at the start, run2 from a movement speed
-- between 369.36 (the fastest without it) and 380 (the slowest with it), and Run again below. The step itself, 375, is not in the replays.
-- While he holds Piercing Arrow his clip is Spell1_Walk (VarusQ.lua) whatever the speed; the first pass here after it sets the clip of his
-- speed (Riot: about 0.2 s after his speed comes back).
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 0 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "VarusQ" }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 0 } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "MS" } },
    { Function = BBIf, Params = { Src1Var = "MS", Value2 = 375, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 2, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 2 } },
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "run2", OwnerVar = "Owner" } },
      } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 1 } },
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "run", OwnerVar = "Owner" } },
      } },
    } },
  } },
}

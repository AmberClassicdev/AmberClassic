-- NOT RETAIL. GalioRunicSkin (1.0.0.132 script; the only buff of his own that CharScriptGalio adds). His fast run, which the 132 script does not have:
-- Run is replaced by Run2 from 380 movement speed and given back below, once at each change (Riot's 1.0.0.150 to 152 replays with Gatekeeper Galio:
-- 372 without it, 380 for 727 s with it). Only that skin has the clip in the 150 files; Galio's other skins kept Run there (1 804 s at 395 or more).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Append = {
      { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 1 } },
    } },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Append = {
      { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "MS" } },
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "SkinID" } },
      { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 4, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "MS", SrcValue = 0 } },
      } },
      { Function = BBIf, Params = { Src1Var = "MS", Value2 = 380, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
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

-- NOT RETAIL. CharScriptLeeSin (1.0.0.132 character script). The fast run of Muay Thai Lee Sin, which the 132 script does not have: Run is replaced by
-- Run2 when he is fast and given back below, once at each change (Riot's 1.0.0.151 and 152 replays with that skin: 375 for 3144 s without it, 391.87
-- for 862 s with it; 390 is a choice between the two). Only that skin has the clip in the 150 files; the server sends nothing for the others.
Patches = {
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Append = {
      { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "MS" } },
      { Function = BBIf, Params = { Src1Var = "MS", Value2 = 390, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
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

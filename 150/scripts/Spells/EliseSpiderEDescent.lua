-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Rappel's second cast: Elise comes down on the target enemy (see EliseSpiderEInitial and EliseSpiderE).
TargetExecuteBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", Src2Var = "Owner", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RappelTarget", SrcVar = "Target" } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RappelSet", SrcValue = 1 } },
    { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EliseSpiderE", ResetDuration = 0 } },
  } },
}

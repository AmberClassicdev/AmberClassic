-- NOT RETAIL. CharScriptVeigar (1.0.0.132 script: Veigar's character script, which holds Baleful Strike's passive) with the 1.0.0.142 change
-- "Veigar no longer gains Baleful Strike's champion kill bonus when killing champion clones (e.g. Hallucinate)" (patch notes V1.0.0.142,
-- League of Legends wiki). The champion test of CharOnKillUnit is now also a test that the victim is no clone.
Patches = {
  { Global = "CharOnKillUnitBuildingBlocks", Function = "BBIf", Where = { Src1Var = "Target", CompareOp = "CO_IS_TYPE_HERO" }, Blocks = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_CLONE }, SubBlocks = { { Function = "Matched" } } },
  } },
}

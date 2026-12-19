-- NOT RETAIL. YorickSpectralLogic (1.0.0.132 script: a ghoul's own buff) with the 1.0.0.147b change "Ghoul base movement reduced to 300/340/390/443 from
-- 350/380/410/443" at levels 1/6/9/12 (patch notes V1.0.0.147b, League of Legends wiki, revision of 26 September 2012). The 150 data gives the
-- base 300; the script's three steps (at Yorick's levels 3, 6 and 11 in the 132 script, kept: the notes' 1/6/9/12 are not followed) (+30, +30, +40, reaching 450 before the movement speed soft cap brings it to 443) become +40, +50, +60.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBIf", Where = { Value2 = 3 }, Blocks = {
    { Function = BBIf, Params = { Src1Var = "StartingLevel", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIncPermanentStat, Params = { Stat = IncPermanentFlatMovementSpeedMod, TargetVar = "Owner", Delta = 40 } },
    } },
  } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBIf", Where = { Value2 = 6 }, Blocks = {
    { Function = BBIf, Params = { Src1Var = "StartingLevel", Src1VarTable = "InstanceVars", Value2 = 6, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIncPermanentStat, Params = { Stat = IncPermanentFlatMovementSpeedMod, TargetVar = "Owner", Delta = 50 } },
    } },
  } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBIf", Where = { Value2 = 11 }, Blocks = {
    { Function = BBIf, Params = { Src1Var = "StartingLevel", Src1VarTable = "InstanceVars", Value2 = 11, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIncPermanentStat, Params = { Stat = IncPermanentFlatMovementSpeedMod, TargetVar = "Owner", Delta = 60 } },
    } },
  } },
}

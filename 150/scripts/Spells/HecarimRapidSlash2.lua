-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- A Rampage stack: the next Rampage's base cooldown is shorter (see HecarimRapidSlash). The weapon glow of the second stack ends with the stacks.
OnBuffDeactivateBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "RampageGlowShown", Src1VarTable = "CharVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "HecarimRapidSlash2", DestVar = "Left" } },
    { Function = BBIf, Params = { Src1Var = "Left", Value2 = 0, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "RampageGlow", EffectIDVarTable = "CharVars" } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "RampageGlowHeadless", EffectIDVarTable = "CharVars" } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RampageGlowShown", SrcValue = false } },
    } },
  } },
}

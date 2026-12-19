-- NOT RETAIL. LuxLightstrikeKugel, Lux's Lucent Singularity (1.0.0.132 script), with the 1.0.0.135 change (Lux's patch history on the League of
-- Legends wiki): "Cooldown start changed to on-cast from upon detonation" (and "Cooldown increased to 10 seconds from 9", the LSCooldown row;
-- 150 data Cooldown 10). In 132 the slot's cooldown was set at the detonation to the full LSCooldown x (1 + cooldown reduction). Here the cast
-- time is kept (a SelfExecute hook, which the 132 script lacks) and the detonation sets what is left of that cooldown counted from the cast,
-- at least 0. Not done: "Grants vision while in flight" (no source for the bubble's size).
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Append = {
      { Function = BBGetTime, Params = { DestVar = "LuxECastAt", DestVarTable = "CharVars" } },
    } },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSetSlotSpellCooldownTimeVer2", Where = { SrcVar = "NewCooldown" },
    Before = {
      { Function = BBGetTime, Params = { DestVar = "Now" } },
      { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "LuxECastAt", Src2VarTable = "CharVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Elapsed" } },
      { Function = BBMath, Params = { Src1Var = "NewCooldown", Src1Value = 0, Src2Var = "Elapsed", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "NewCooldown" } },
      { Function = BBMath, Params = { Src1Var = "NewCooldown", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "NewCooldown" } },
    } },
}

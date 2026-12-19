-- Lulu, Pix, Faerie Companion: on Lulu (see CharScriptLulu.lua). NOT RETAIL: written for Amberline.
-- While Pix is with her, each attack she launches makes Pix fire its three bolts at the target (LuluFaerieMultishot).
BuffOnLaunchAttackBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "PixAway", Src1VarTable = "CharVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Owner", Src2Var = "Target", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "LuluFaerieMultishot",
            BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
            Duration = 0.5, BuffVarsTable = "NextBuffVars", TickRate = 0.1, CanMitigateDuration = false, IsHiddenOnClient = true } },
      } },
    } },
  } },
}

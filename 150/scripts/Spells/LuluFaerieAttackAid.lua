-- Lulu, Help, Pix!: on an ally Pix is with (see LuluE.lua). NOT RETAIL: written for Amberline.
-- Each attack the ally launches makes Pix fire its three bolts at the target, as for Lulu (LuluFaerieMultishot, cast by Lulu).
-- Lulu is this buff's Caster: in a launch hook Attacker is the ally who attacks (BbHookRouter.RunAttackLaunch), and a bolt buff
-- cast by the ally read the ally's CharVars (no Pix) and cast the ally's extra slot 4 ("Darius has no extra spell 4", 20 December 2026).
BuffOnLaunchAttackBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Owner", Src2Var = "Target", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Caster", BuffName = "LuluFaerieMultishot",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
          Duration = 0.5, BuffVarsTable = "NextBuffVars", TickRate = 0.1, CanMitigateDuration = false, IsHiddenOnClient = true } },
    } },
  } },
}

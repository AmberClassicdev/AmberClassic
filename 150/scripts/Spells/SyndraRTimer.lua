-- Syndra, Unleashed Power: the time her three spheres are away (see SyndraR.lua and SyndraRVisual.lua). NOT RETAIL: written for
-- Amberline (150/scripts/README.md). The name is the 1.0.0.150 stub's, which preloads SyndraRVisual: when it ends the orbit is shown again.
OnBuffDeactivateBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SyndraRVisual", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  } },
}

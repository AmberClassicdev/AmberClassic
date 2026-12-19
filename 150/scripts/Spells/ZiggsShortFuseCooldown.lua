-- Ziggs, Short Fuse: the wait before the fuse is ready again (see CharScriptZiggs.lua). NOT RETAIL: written for Amberline.
-- Its end, at term or shortened to nothing by a cast, gives the fuse back.
SpellToggleSlot = nil
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZiggsShortFuse", BuffAddType = BUFF_RENEW_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}

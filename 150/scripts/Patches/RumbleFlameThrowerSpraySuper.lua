-- NOT RETAIL. RumbleFlameThrowerSpraySuper (1.0.0.132 script, a spray of Flamespitter in the Danger Zone): as Patches/RumbleFlameThrowerSpray.lua;
-- its 150 stub preloads the same buff.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBApplyDamage", Where = { DamageVar = "Damage" }, Blocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Target", CasterVar = "Owner", BuffName = "RumbleFlameThrowerBurn" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "RumbleFlameThrowerBurn", BuffAddType = BUFF_REPLACE_EXISTING,
          BuffType = BUFF_Internal, Duration = 1, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, BuffVarsTable = "NextBuffVars",
          TickRate = 0.05, CanMitigateDuration = false, IsHiddenOnClient = true } },
      { Function = "Matched" },
    } },
  } },
}

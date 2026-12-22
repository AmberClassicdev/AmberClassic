-- NOT RETAIL. RumbleFlameThrowerSpray (1.0.0.132 script, a spray of Flamespitter). The 150 stub of this script preloads a new buff,
-- RumbleFlameThrowerBurn: the spray burns only a unit that does not hold it (Patches/RumbleFlameThrower.lua has the measure).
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

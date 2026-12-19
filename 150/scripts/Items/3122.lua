-- NOT RETAIL. Wicked Hatchet (1.0.0.150). UNIQUE Passive: basic attacks inflict Grievous Wounds on enemy champions, 50% reduced healing
-- and regeneration for 1.5 seconds. Numbers: the item description of patch 1.0.0.150 (wiki item page of that patch). The release's stub preloads GrievousWound and Internal_50MS, the pair the 1.0.0.132 scripts use for
-- the halved heal (GrievousWound halves a heal while its holder has Internal_50MS); both are read from the 132 scripts.
ItemOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "Internal_50MS", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1.5, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "GrievousWound", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1, Duration = 1.5, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  } },
}

-- NOT RETAIL. Wicked Hatchet (1.0.0.150). UNIQUE Passive: basic attacks inflict Grievous Wounds on enemy champions, 50% reduced healing
-- and regeneration for 1.5 seconds. Numbers: the item's description in the 1.0.0.150 client text. The release's stub preloads GrievousWound and Internal_50MS, the pair the 1.0.0.132 scripts use for
-- the halved heal (GrievousWound halves a heal while its holder has Internal_50MS); both are read from the 132 scripts.
-- Internal_50MS is the holder's own (its attacker is the target, as in every 1.0.0.132 script that wounds): GrievousWound looks for that one
-- and does nothing without it. Riot's wounds of this item halved the regeneration (151, 4 of 4).
-- The stub also preloads executionersCalling_tar.troy: Riot's replays (151, 4 hits) create it on the champion when the wound is new, not when
-- a hit only renews it.
ItemOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Target", CasterVar = "Nothing", BuffName = "GrievousWound" }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "executionersCalling_tar.troy", BoneName = "head", Flags = 0, EffectIDVar = "Wound", TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Target", BuffName = "Internal_50MS", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1.5, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "GrievousWound", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1, Duration = 1.5, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  } },
}

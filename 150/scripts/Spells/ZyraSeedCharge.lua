-- Zyra, Rampant Growth: her charges, the ammunition buff on her (see ZyraSeed.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Built like the shipped AkaliShadowDance, the count is one more than the seeds ready. Riot's traffic (150 f71e8496 and four 152 games): the buff
-- appears when the spell is learnt, type 26, count 2 (one seed) with ZyraSeed's Effect1 x (1 + cooldown stat) to run (16.32 s at rank 1),
-- count 3 for 25000 s when both seeds are ready.
PersistsThroughDeath = true
BuffName = "ZyraSeedCharge"
BuffTextureName = "ZyraW.dds"
BuffOnUpdateAmmoBuildingBlocks = {
  { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "ZyraSeedCharge", DestVar = "Count" } },
  { Function = BBIf, Params = { Src1Var = "Count", Value2 = 2, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZyraSeedCharge",
        BuffAddType = BUFF_STACKS_AND_RENEWS, StacksExclusive = true, BuffType = BUFF_AmmoStack, MaxStack = 3, NumberOfStacks = 1, Duration = 25000,
        BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "WLevel", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Owner", Function = GetSlotSpellLevel } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Recharge", SpellName = "ZyraSeed", Effect = 1, LevelVar = "WLevel" } },
    { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
    { Function = BBMath, Params = { Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD } },
    { Function = BBMath, Params = { Src1Var = "Recharge", Src2Var = "Multiplier", Src1Value = 0, Src2Value = 0, DestVar = "Recharge", MathOp = MO_MULTIPLY } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZyraSeedCharge",
        BuffAddType = BUFF_STACKS_AND_RENEWS, StacksExclusive = true, BuffType = BUFF_AmmoStack, MaxStack = 3, NumberOfStacks = 1, Duration = 0, DurationVar = "Recharge",
        BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}

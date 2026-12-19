-- Lulu, Whimsy (W), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- On an ally (or herself): for Effect5 seconds, Effect1 % movement speed and Effect2 ability power (LuluWBuff). On an enemy: a bolt
-- (LuluWTwo, Data*ExtraSpell6: extra slot 5) that turns the target into a critter for Effect3 seconds: it cannot attack or cast and loses
-- Effect4 movement speed. Coefficient (0.6) is not used: no source of the time says what it scaled.
TargetExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBIf, Params = { Src1Var = "Owner", Src2Var = "Target", CompareOp = CO_SAME_TEAM }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Speed", Effect = 1, LevelVar = "Level" } },
    { Function = BBMath, Params = { Src1Var = "Speed", Src1Value = 0, Src2Value = 0.01, DestVar = "Speed", DestVarTable = "NextBuffVars",
        MathOp = MO_MULTIPLY } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Power", DestVarTable = "NextBuffVars", Effect = 2, LevelVar = "Level" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Duration", Effect = 5, LevelVar = "Level" } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "LuluWBuff", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Duration",
        BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
    { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Target", PosVar = "TargetPos", EndPosVar = "TargetPos",
        OverrideCastPosition = false, SlotNumber = 5, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
        OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
        UpdateAutoAttackTimer = false } },
  } },
}

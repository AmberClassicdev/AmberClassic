-- Varus, as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Living Vengeance (VarusPassiveBuff) and Blighted Quiver's on-hit part (VarusW) stay on him for the whole game.
CharOnActivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "VarusPassiveBuff", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "VarusW", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "VarusRunSpeed", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
  -- Riot's replays: the looping mask of his weapon, at the start and at each respawn.
  { Function = BBPlayAnimation, Params = { AnimationName = "weapon_mask", ScaleTime = 0, TargetVar = "Owner", Loop = true, Blend = false, Lock = false } },
}
CharOnResurrectBuildingBlocks = {
  { Function = BBPlayAnimation, Params = { AnimationName = "weapon_mask", ScaleTime = 0, TargetVar = "Owner", Loop = true, Blend = false, Lock = false } },
}
-- Tooltip numbers (the 150 client fills them from the script; Riot's replays, SpellTooltipVariables of Varus's own spellbook, 1.0.0.151,
-- no 150 replay has him): Piercing Arrow (+@f1@) to (+@f2@) = his total attack damage x the record's Coefficient (1.0), and x 1.65 for
-- the full charge (the series' ratio is 1.65 in all 3 900 samples; VarusQ.lua's damage grows to it as well), Hail of Arrows
-- (+@f1@) = 0.6 bonus attack damage (2.1 at the start, +6 for 10 more attack damage). Without these writes the client shows +0.
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "TotalAD" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "QRatio", SpellName = "VarusQ", DataField = "Coefficient" } },
  { Function = BBMath, Params = { Src1Var = "TotalAD", Src2Var = "QRatio", Src1Value = 0, Src2Value = 0, DestVar = "QMin", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "QMin", Src1Value = 0, Src2Value = 1.65, DestVar = "QMax", MathOp = MO_MULTIPLY } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "QMin", Index = 1, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "QMax", Index = 2, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 0.6, DestVar = "EBonus", MathOp = MO_MULTIPLY } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "EBonus", Index = 1, SlotNumber = 2, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
}

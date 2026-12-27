-- Zyra, as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Rise of the Thorns (ZyraPassiveDeathDisplay), Rampant Growth's charges (ZyraSeedCharge, given once the spell is learnt) and its
-- passive cooldown reduction.
CharOnActivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZyraPassiveDeathDisplay",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
      Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
-- Tooltip numbers (the 150 client fills them from the script; Riot's 1.0.0.150 replay f71e8496 of Zyra, SpellTooltipVariables of her own
-- spellbook): Deadly Bloom and Grasping Roots (+@f3@) = what a plant deals, 6 x her level + 8 (68 at level 10 up to 116 at level 18, +6 at
-- each level-up); the plants' own damage follows it (ZyraGraspingPlantAttack, ZyraThornPlantMissile).
-- Rampant Growth @f1@ = the seconds a seed takes to be stored, ZyraSeed's Effect1 x (1 + cooldown stat) (16.32 at rank 1, 12.6 at rank 5 with
-- the cooldown reduction of the game). Without these writes the client shows +0.
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "OwnerLevel" } },
  { Function = BBMath, Params = { Src1Var = "OwnerLevel", Src1Value = 0, Src2Value = 6, DestVar = "PlantDamage", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "PlantDamage", Src1Value = 0, Src2Value = 8, DestVar = "PlantDamage", MathOp = MO_ADD } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "PlantDamage", Index = 3, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "PlantDamage", Index = 3, SlotNumber = 2, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "WLevel" } },
  { Function = BBIf, Params = { Src1Var = "WLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Recharge", SpellName = "ZyraSeed", Effect = 1, LevelVar = "WLevel" } },
    { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
    { Function = BBMath, Params = { Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD } },
    { Function = BBMath, Params = { Src1Var = "Recharge", Src2Var = "Multiplier", Src1Value = 0, Src2Value = 0, DestVar = "Recharge", MathOp = MO_MULTIPLY } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "Recharge", Index = 1, SlotNumber = 1, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "ZyraSeedCharge" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZyraSeedCharge",
          BuffAddType = BUFF_STACKS_AND_RENEWS, StacksExclusive = true, BuffType = BUFF_AmmoStack, MaxStack = 3, NumberOfStacks = 2, Duration = 0, DurationVar = "Recharge",
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
  } },
}
UpdateSelfBuffStatsBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "WLevel", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBIf, Params = { Src1Var = "WLevel", Value2 = 1, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Reduction", SpellName = "ZyraSeed", Effect = 2, LevelVar = "WLevel" } },
    { Function = BBMath, Params = { Src1Var = "Reduction", Src1Value = 0, Src2Value = -0.01, DestVar = "Reduction", MathOp = MO_MULTIPLY } },
    { Function = BBIncStat, Params = { Stat = IncPercentCooldownMod, TargetVar = "Owner", DeltaVar = "Reduction", Delta = 0 } },
  } },
}
-- Grasping Roots holds Zyra herself in place, the shipped Root for 0.3 s, given with the CastSpellAns: 0 to 1 ms after it in the 120 casts of
-- the two spectator replays (73f62efa, aaa4bb8d, 1.0.0.152), and 0 to 0.25 s after it, never after the first vine, in the 1.0.0.150 replay
-- f71e8496 (58 casts, a player's stream, whose arrival times spread). She walks again 0.34 s after the start of the cast at the earliest, while
-- the vines still grow. (Until 24 December 2026 the spell's SelfExecute gave it, at the end of the cast, which held her 0.27 s too long.)
CharOnSpellCastBuildingBlocks = {
  { Function = BBGetCastInfo, Params = { DestVar = "SpellName", Info = GetSpellName } },
  { Function = BBIf, Params = { Src1Var = "SpellName", Value2 = "ZyraGraspingRoots", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "Root", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Snare, MaxStack = 1, NumberOfStacks = 1, Duration = 0.3, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}

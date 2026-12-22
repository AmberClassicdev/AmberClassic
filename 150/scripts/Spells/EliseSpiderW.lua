-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Skittering Frenzy: for Effect4 (3) s Elise gains Effect2 (60/80/100/120/140)% attack speed, and so do her spiderlings for 3.5 s
-- (EliseSpiderWSpiderling, the duration of Riot's 1.0.0.150 traffic; EliseSpiderlingStats holds the passive Effect5%); while it lasts she
-- heals Effect1 + Coefficient ability power when she or a spiderling attacks (EliseR and EliseSpiderlingStats). The 150 record's Effect1 is 4 at every rank and its Coefficient 0.02: the heal is small;
-- the tooltip names the same fields.
-- Not while Rappel (EliseSpiderE) holds her: in Riot's 150/151 replays no spell of hers but the descent is cast during any of 50 Rappels
-- (RiotZed 4.17 blocks them the same way). Without it a Human Form cast in Rappel left the spider E in her human book.
CanCastBuildingBlocks = {
  { Function = BBSetReturnValue, Params = { SrcValue = true } },
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Nothing", BuffName = "EliseSpiderE" }, SubBlocks = {
    { Function = BBSetReturnValue, Params = { SrcValue = false } },
  }},
}
SelfExecuteBuildingBlocks = {
  { Function = BBGetSpellEffect, Params = { DestVar = "Duration", Effect = 4 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EliseSpiderW", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Haste, Duration = 0, DurationVar = "Duration", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "WLevel" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Haste", Effect = 2, SpellName = "EliseSpiderW", LevelVar = "WLevel" } },
  { Function = BBMath, Params = { Src1Var = "Haste", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "Haste" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Haste", SrcVar = "Haste" } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 25000, Flags = "AffectFriends AffectMinions NotAffectSelf ", IteratorVar = "Pet" }, SubBlocks = {
    { Function = BBIfHasBuff, Params = { OwnerVar = "Pet", BuffName = "EliseSpiderlingStats", AttackerVar = "Owner" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Pet", AttackerVar = "Pet", BuffName = "EliseSpiderWSpiderling", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Haste, Duration = 3.5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    } },
  } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "WLevel" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Haste", Effect = 2, SpellName = "EliseSpiderW", LevelVar = "WLevel" } },
  { Function = BBMath, Params = { Src1Var = "Haste", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "Haste" } },
  { Function = BBIncStat, Params = { Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Haste" } },
}
-- Her spider runs with the clip Spell2 while the buff lasts (Riot's servers, ten games, four of them of 1.0.0.150: 275 of 279 buffs).
OnBuffActivateBuildingBlocks = {
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Spell2", OwnerVar = "Owner" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Run", OwnerVar = "Owner" } },
}

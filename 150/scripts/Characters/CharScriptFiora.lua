-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Fiora. Duelist: every hit she lands with an attack or Lunge renews FioraDuelistHot (6 s); hits on champions stack it up to 4 times.
-- Each stack restores 7 + level health over the 6 s (the numbers are the RiotZed 4.17 kit's, git.riotzed.com/RiotZed/server-public, MIT;
-- the wiki's patch history lists no Duelist change between release and 1.0.0.152). Riposte's passive attack damage is FioraRiposteBuff.
-- A champion kill refreshes Burst of Speed; an assist takes half its base cooldown off (the 150 tooltip).
CharOnActivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "APBonusDamageToTowers", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraDuelist", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraRun", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
}
CharOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_AI }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
          { Function = BBSetVarInTable, Params = { DestVar = "HotMax", SrcValue = 4 } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "FioraDuelistHot", DestVar = "HotMax" } },
          { Function = BBMath, Params = { Src1Var = "HotMax", Src1Value = 0, Src2Value = 1, MathOp = MO_MAX, DestVar = "HotMax" } },
        } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraDuelistHot", BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_CombatEnchancer, Duration = 6, MaxStack = 0, MaxStackVar = "HotMax", NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraDuelistHotParticle", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 6, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
        { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "FioraDuelistHot", DestVar = "HotCount" } },
        { Function = BBIf, Params = { Src1Var = "HotCount", Value2 = 2, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraDuelistHotParticle2", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 6, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
        } },
        { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", BuffName = "FioraFlurry", AttackerVar = "Owner" }, SubBlocks = {
          { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "FlurryLevel" } },
          { Function = BBGetSpellEffect, Params = { DestVar = "MSDuration", Effect = 4, SpellName = "FioraFlurry", LevelVar = "FlurryLevel" } },
          { Function = BBGetSpellEffect, Params = { DestVar = "MaxStacks", Effect = 5, SpellName = "FioraFlurry", LevelVar = "FlurryLevel" } },
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraFlurryDummy", BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_CombatEnchancer, Duration = 0, DurationVar = "MSDuration", MaxStack = 0, MaxStackVar = "MaxStacks", NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
        } },
      } },
    } },
  } },
}
CharOnKillUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, Src = 0, BroadcastEvent = false } },
  } },
}
CharOnAssistUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "Level" } },
    { Function = BBIf, Params = { Src1Var = "Level", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBGetSpellEffect, Params = { DestVar = "Base", Effect = 0, DataField = "Cooldown", DataFieldByLevel = true, SpellName = "FioraFlurry", LevelVar = "Level" } },
      { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellCooldownTime, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "Left" } },
      { Function = BBMath, Params = { Src1Var = "Base", Src1Value = 0, Src2Value = 2, MathOp = MO_DIVIDE, DestVar = "Half" } },
      { Function = BBMath, Params = { Src1Var = "Left", Src1Value = 0, Src2Var = "Half", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Left" } },
      { Function = BBMath, Params = { Src1Var = "Left", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Left" } },
      { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, Src = 0, BroadcastEvent = false, SrcVar = "Left" } },
    } },
  } },
}
-- Riposte's passive shows in her buff bar from the first pass after Riposte is learnt, once per game (Riot's 1.0.0.151 replays: the two Fiora
-- have one add each, type Aura, 25000 s, 0 and 0.12 s after the rank).
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "RiposteRank" } },
  { Function = BBIf, Params = { Src1Var = "RiposteRank", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "FioraRiposteBuff" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraRiposteBuff", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    } },
  } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadSpell, Params = { Name = "apbonusdamagetotowers" } },
  { Function = BBPreloadSpell, Params = { Name = "championchampiondelta" } },
  { Function = BBPreloadSpell, Params = { Name = "fioraduelist" } },
  { Function = BBPreloadSpell, Params = { Name = "fiorarun" } },
  { Function = BBPreloadSpell, Params = { Name = "fioraripostebuff" } },
}

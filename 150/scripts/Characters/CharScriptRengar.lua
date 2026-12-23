-- Rengar, as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Ferocity (his PAR_OTHER pool, five points): Savagery, Battle Roar and Bola Strike each give one when they touch an enemy; at five, the
-- next of the three is empowered and spends them all (CharVars.Empowered, read by the spell), and its icons go back to normal in the
-- same frame (RengarManager.lua sets the empowered ones). Battle Roar and Bola Strike end Thrill of
-- the Hunt, Savagery does not: Riot's server (1.0.0.151 replays, 12 Savagery casts in the stealth) kept RengarR until the empowered attack was
-- launched or the leap began, up to 1.1 s later, and took it away in the frame of a Battle Roar or a Bola Strike (4 of 4).
-- Unseen Predator is RengarNewPassive.
CharOnActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Empowered", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "HuntAbility", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "BasicSaved", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "RestoreBasic", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarNewPassive", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0.1, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarManager", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarRunSpeed", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
      Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
CharOnSpellCastBuildingBlocks = {
  { Function = BBGetCastInfo, Params = { DestVar = "Slot", Info = GetSpellSlot } },
  { Function = BBIf, Params = { Src1Var = "Slot", Value2 = 3, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "DoesntTriggerSpellCasts", Src1VarTable = "SpellVars", Value2 = true, CompareOp = CO_NOT_EQUAL },
      SubBlocks = {
      -- Bonetooth Necklace (Items/3166.lua): with 14 trophies, the first ability used in Thrill of the Hunt gives 1 more Ferocity
      -- (CharVars.HuntAbility, set by RengarR.lua: Savagery leaves the stealth on, so a second ability can follow in it).
      { Function = BBSetVarInTable, Params = { DestVar = "TrophyFerocity", SrcValue = 0 } },
      { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "RengarR" }, SubBlocks = {
        { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "RengarTrophyStacks", DestVar = "Trophies" } },
        { Function = BBIf, Params = { Src1Var = "Trophies", Value2 = 14, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
          { Function = BBIf, Params = { Src1Var = "HuntAbility", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
            { Function = BBSetVarInTable, Params = { DestVar = "TrophyFerocity", SrcValue = 1 } },
          } },
        } },
        { Function = BBSetVarInTable, Params = { DestVar = "HuntAbility", DestVarTable = "CharVars", SrcValue = 0 } },
      } },
      { Function = BBIf, Params = { Src1Var = "Slot", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
        { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarR" } },
      } },
      { Function = BBGetPAROrHealth, Params = { DestVar = "Ferocity", OwnerVar = "Owner", Function = GetPAR, PARType = PAR_OTHER } },
      { Function = BBSetVarInTable, Params = { DestVar = "Empowered", DestVarTable = "CharVars", SrcValue = 0 } },
      { Function = BBIf, Params = { Src1Var = "Ferocity", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Empowered", DestVarTable = "CharVars", SrcValue = 1 } },
        { Function = BBIncPAR, Params = { TargetVar = "Owner", Delta = -5, PARType = PAR_OTHER } },
        { Function = BBSetSlotSpellIcon, Params = { OwnerVar = "Owner", SlotType = SpellSlots, SlotNumber = 0, SpellbookType = SPELLBOOK_CHAMPION,
            IconIndex = 1 } },
        { Function = BBSetSlotSpellIcon, Params = { OwnerVar = "Owner", SlotType = SpellSlots, SlotNumber = 1, SpellbookType = SPELLBOOK_CHAMPION,
            IconIndex = 1 } },
        { Function = BBSetSlotSpellIcon, Params = { OwnerVar = "Owner", SlotType = SpellSlots, SlotNumber = 2, SpellbookType = SPELLBOOK_CHAMPION,
            IconIndex = 1 } },
        -- The empowered cast has no cooldown of its own: the spell gives each basic ability back what was left of its cooldown when
        -- Ferocity reached five, at its cast frame, after the engine charged the cast (RengarManager.lua saved the times).
        { Function = BBIf, Params = { Src1Var = "BasicSaved", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetVarInTable, Params = { DestVar = "BasicSaved", DestVarTable = "CharVars", SrcValue = 0 } },
          { Function = BBSetVarInTable, Params = { DestVar = "RestoreBasic", DestVarTable = "CharVars", SrcValue = 1 } },
        } },
      } },
      { Function = BBIf, Params = { Src1Var = "TrophyFerocity", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBIncPAR, Params = { TargetVar = "Owner", Delta = 1, PARType = PAR_OTHER } },
      } },
    } },
  } },
}
-- Tooltip numbers (the 150 client fills them from the script; read off Riot's 1.0.0.150/151 replays of Rengar, SpellTooltipVariables of his
-- own spellbook): Savagery @f1@ = the Ferocity bonus damage, RengarQ's Effect2 share of his total attack damage (what
-- RengarQBuffBonusInternal adds), Thrill of the Hunt @f1@ = how long it lasts, RengarR's Effect2 (5 s in 130 of Riot's 150 samples, 8 s in
-- the 20 with Bonetooth Necklace's 14 trophies, +3 s as RengarR.lua adds).
-- Battle Roar's cooldown line is @f2@ and the next rank's @f3@, both x (1 + cooldown stat), written before the spell is learned too
-- (Riot's 1.0.0.150 replay: 14.4 and 13.44, then 13.44 and 12.48 ... 7.81 and 7.81 at rank 5; 1.0.0.151: 15 and 14 at the start). The
-- 1.0.0.150 record leaves the cooldown of ranks 1 to 5 at 0: 16 less the rank, as RengarW.lua sets it.
-- Without these writes the client shows +0 whatever Rengar owns.
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "WLevel" } },
  { Function = BBIf, Params = { Src1Var = "WLevel", Value2 = 1, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "WLevel", SrcValue = 1 } },
  } },
  { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
  { Function = BBMath, Params = { Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD } },
  { Function = BBMath, Params = { Src2Var = "WLevel", Src1Value = 16, Src2Value = 0, DestVar = "WCooldown", MathOp = MO_SUBTRACT } },
  { Function = BBMath, Params = { Src1Var = "WCooldown", Src1Value = 0, Src2Value = 1, DestVar = "WNext", MathOp = MO_SUBTRACT } },
  { Function = BBIf, Params = { Src1Var = "WLevel", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "WNext", SrcVar = "WCooldown" } },
  } },
  { Function = BBMath, Params = { Src1Var = "WCooldown", Src2Var = "Multiplier", Src1Value = 0, Src2Value = 0, DestVar = "WCooldown", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "WNext", Src2Var = "Multiplier", Src1Value = 0, Src2Value = 0, DestVar = "WNext", MathOp = MO_MULTIPLY } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "WCooldown", Index = 2, SlotNumber = 1, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "WNext", Index = 3, SlotNumber = 1, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 0, DestVar = "QLevel" } },
  { Function = BBIf, Params = { Src1Var = "QLevel", Value2 = 1, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "QLevel", SrcValue = 1 } },
  } },
  { Function = BBGetSpellEffect, Params = { DestVar = "QRatio", SpellName = "RengarQ", Effect = 2, LevelVar = "QLevel" } },
  { Function = BBMath, Params = { Src1Var = "QRatio", Src1Value = 0, Src2Value = 0.01, DestVar = "QRatio", MathOp = MO_MULTIPLY } },
  { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "TotalAD" } },
  { Function = BBMath, Params = { Src1Var = "TotalAD", Src2Var = "QRatio", Src1Value = 0, Src2Value = 0, DestVar = "QBonus", MathOp = MO_MULTIPLY } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "QBonus", Index = 1, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "RLevel" } },
  { Function = BBIf, Params = { Src1Var = "RLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "RDuration", SpellName = "RengarR", Effect = 2, LevelVar = "RLevel" } },
    { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "RengarTrophyStacks", DestVar = "Trophies" } },
    { Function = BBIf, Params = { Src1Var = "Trophies", Value2 = 14, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "RDuration", Src1Value = 0, Src2Value = 3, DestVar = "RDuration", MathOp = MO_ADD } },
    } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "RDuration", Index = 1, SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  } },
}

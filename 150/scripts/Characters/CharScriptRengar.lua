-- Rengar, as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Ferocity (his PAR_OTHER pool, five points): Savagery, Battle Roar and Bola Strike each give one when they touch an enemy; at five, the
-- next of the three is empowered and spends them all (CharVars.Empowered, read by the spell), and its icons go back to normal in the
-- same frame (RengarManager.lua sets the empowered ones). Thrill of the Hunt ends when he uses one of
-- them. Unseen Predator is RengarNewPassive.
CharOnActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Empowered", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "BasicSaved", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "RestoreBasic", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarNewPassive", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0.1, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarManager", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
      Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
CharOnSpellCastBuildingBlocks = {
  { Function = BBGetCastInfo, Params = { DestVar = "Slot", Info = GetSpellSlot } },
  { Function = BBIf, Params = { Src1Var = "Slot", Value2 = 3, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "DoesntTriggerSpellCasts", Src1VarTable = "SpellVars", Value2 = true, CompareOp = CO_NOT_EQUAL },
      SubBlocks = {
      -- Bonetooth Necklace (Items/3166.lua): with 14 trophies, the first ability out of Thrill of the Hunt gives 1 more Ferocity.
      { Function = BBSetVarInTable, Params = { DestVar = "TrophyFerocity", SrcValue = 0 } },
      { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "RengarR" }, SubBlocks = {
        { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "RengarTrophyStacks", DestVar = "Trophies" } },
        { Function = BBIf, Params = { Src1Var = "Trophies", Value2 = 14, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
          { Function = BBSetVarInTable, Params = { DestVar = "TrophyFerocity", SrcValue = 1 } },
        } },
      } },
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarR" } },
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

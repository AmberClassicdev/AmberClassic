-- NOT RETAIL. The stealth-detecting mist of Hextech Sweeper (3187) and Grez's Spectral Lantern (3159), 1.0.0.150: vision of the target
-- area for 10 seconds, 1 minute cooldown. The 1.0.0.132 script of this name kept its area 6 seconds; the 1.0.0.150 descriptions of both
-- items say 10, and so does the League of Legends wiki (Hextech Sweeper's patch history, V1.0.0.150: "Active effect increased from 6 second
-- duration to 10 seconds"; Grez's Spectral Lantern's page, revision of 27 October 2012). The area itself is the 1.0.0.132 HextechSweeperArea buff,
-- given the cast's target point as the 132 script gives it.
-- The window buff of this name that Items/3187 keeps on its holder is the item's cooldown reduction, as in the 1.0.0.132 script (1.0.0.150
-- client text, game_item_tooltip_3187: "UNIQUE Passive: +10% Cooldown Reduction").
OnBuffActivateBuildingBlocks = {
  { Function = BBIncPermanentStat, Params = { Stat = IncPermanentPercentCooldownMod, TargetVar = "Owner", Delta = -0.1 } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBIncPermanentStat, Params = { Stat = IncPermanentPercentCooldownMod, TargetVar = "Owner", Delta = 0.1 } },
}
SelfExecuteBuildingBlocks = {
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "TargetPos", SrcVar = "TargetPos" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Attacker", AttackerVar = "Attacker", BuffName = "HextechSweeperArea", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 10, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
TargetExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 0, DestVar = "Slot0" } },
  { Function = BBIf, Params = { Src1Var = "Slot0", Value2 = "HextechSweeper", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 0, Src = 60, BroadcastEvent = false } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 1, DestVar = "Slot1" } },
  { Function = BBIf, Params = { Src1Var = "Slot1", Value2 = "HextechSweeper", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 1, Src = 60, BroadcastEvent = false } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 2, DestVar = "Slot2" } },
  { Function = BBIf, Params = { Src1Var = "Slot2", Value2 = "HextechSweeper", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 2, Src = 60, BroadcastEvent = false } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 3, DestVar = "Slot3" } },
  { Function = BBIf, Params = { Src1Var = "Slot3", Value2 = "HextechSweeper", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 3, Src = 60, BroadcastEvent = false } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 4, DestVar = "Slot4" } },
  { Function = BBIf, Params = { Src1Var = "Slot4", Value2 = "HextechSweeper", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 4, Src = 60, BroadcastEvent = false } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 5, DestVar = "Slot5" } },
  { Function = BBIf, Params = { Src1Var = "Slot5", Value2 = "HextechSweeper", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 5, Src = 60, BroadcastEvent = false } },
  } },
}

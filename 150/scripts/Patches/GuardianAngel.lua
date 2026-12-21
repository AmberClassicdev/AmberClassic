-- NOT RETAIL. GuardianAngel, the four seconds of the revival (1.0.0.132 buff script).
-- Patch notes V1.0.0.146: "The following items will now display their cooldown on the item itself, rather than with a buff: ..., Banshee's
-- Veil, Guardian Angel, Sheen, Lich Bane, Trinity Force, ...".
-- Riot's 1.0.0.150/151 replays: HasBeenRevived is never sent, and at the end of the revival a 300 s SetCooldown goes to the item's slot. The
-- marker becomes Internal; 300 is its own duration in the 132 script. The item is found by its spell name, as WillRevive finds it.
Patches = {
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "HasBeenRevived" }, Set = { BuffType = BUFF_Internal }, Before = {
    { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
      { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 0, DestVar = "Slot0" } },
      { Function = BBIf, Params = { Src1Var = "Slot0", Value2 = "GuardianAngel", CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 0, Src = 300, BroadcastEvent = false } },
      } },
      { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 1, DestVar = "Slot1" } },
      { Function = BBIf, Params = { Src1Var = "Slot1", Value2 = "GuardianAngel", CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 1, Src = 300, BroadcastEvent = false } },
      } },
      { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 2, DestVar = "Slot2" } },
      { Function = BBIf, Params = { Src1Var = "Slot2", Value2 = "GuardianAngel", CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 2, Src = 300, BroadcastEvent = false } },
      } },
      { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 3, DestVar = "Slot3" } },
      { Function = BBIf, Params = { Src1Var = "Slot3", Value2 = "GuardianAngel", CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 3, Src = 300, BroadcastEvent = false } },
      } },
      { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 4, DestVar = "Slot4" } },
      { Function = BBIf, Params = { Src1Var = "Slot4", Value2 = "GuardianAngel", CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 4, Src = 300, BroadcastEvent = false } },
      } },
      { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 5, DestVar = "Slot5" } },
      { Function = BBIf, Params = { Src1Var = "Slot5", Value2 = "GuardianAngel", CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 5, Src = 300, BroadcastEvent = false } },
      } },
    } },
  } },
}

-- NOT RETAIL. TearOfTheGoddessTrack, the ability charges of Tear of the Goddess, Archangel's Staff and Manamune (1.0.0.132 buff script: two charges at
-- most, one more every 3 seconds).
-- Riot's 1.0.0.150/151 replays: the use that takes the last charge sends a SetCooldown to the item's slot in its own frame, with the time left
-- until the next charge; a use that leaves a charge sends none, and it still goes out at the 1000 mana cap. The item is found by its spell name.
Patches = {
  { Global = "BuffOnSpellCastBuildingBlocks", Append = {
    { Function = BBIf, Params = { Src1Var = "CooldownResevoir", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "SpentCharge", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBGetTime, Params = { DestVar = "Now" } },
        { Function = BBMath, Params = { Src1Var = "LastTimeExecuted", Src1VarTable = "InstanceVars", Src2Var = "Now", Src1Value = 0, Src2Value = 0, DestVar = "ChargeWait", MathOp = MO_SUBTRACT } },
        { Function = BBMath, Params = { Src1Var = "ChargeWait", Src1Value = 0, Src2Value = 3, DestVar = "ChargeWait", MathOp = MO_ADD } },
        { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 0, DestVar = "Slot0" } },
        { Function = BBIf, Params = { Src1Var = "Slot0", Value2 = "TearsDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 0, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
        { Function = BBIf, Params = { Src1Var = "Slot0", Value2 = "ArchAngelsDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 0, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
        { Function = BBIf, Params = { Src1Var = "Slot0", Value2 = "ManamuneDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 0, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
        { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 1, DestVar = "Slot1" } },
        { Function = BBIf, Params = { Src1Var = "Slot1", Value2 = "TearsDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 1, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
        { Function = BBIf, Params = { Src1Var = "Slot1", Value2 = "ArchAngelsDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 1, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
        { Function = BBIf, Params = { Src1Var = "Slot1", Value2 = "ManamuneDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 1, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
        { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 2, DestVar = "Slot2" } },
        { Function = BBIf, Params = { Src1Var = "Slot2", Value2 = "TearsDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 2, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
        { Function = BBIf, Params = { Src1Var = "Slot2", Value2 = "ArchAngelsDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 2, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
        { Function = BBIf, Params = { Src1Var = "Slot2", Value2 = "ManamuneDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 2, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
        { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 3, DestVar = "Slot3" } },
        { Function = BBIf, Params = { Src1Var = "Slot3", Value2 = "TearsDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 3, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
        { Function = BBIf, Params = { Src1Var = "Slot3", Value2 = "ArchAngelsDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 3, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
        { Function = BBIf, Params = { Src1Var = "Slot3", Value2 = "ManamuneDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 3, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
        { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 4, DestVar = "Slot4" } },
        { Function = BBIf, Params = { Src1Var = "Slot4", Value2 = "TearsDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 4, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
        { Function = BBIf, Params = { Src1Var = "Slot4", Value2 = "ArchAngelsDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 4, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
        { Function = BBIf, Params = { Src1Var = "Slot4", Value2 = "ManamuneDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 4, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
        { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 5, DestVar = "Slot5" } },
        { Function = BBIf, Params = { Src1Var = "Slot5", Value2 = "TearsDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 5, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
        { Function = BBIf, Params = { Src1Var = "Slot5", Value2 = "ArchAngelsDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 5, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
        { Function = BBIf, Params = { Src1Var = "Slot5", Value2 = "ManamuneDummySpell", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 5, Src = 0, SrcVar = "ChargeWait", BroadcastEvent = false } },
        } },
      } },
    } },
  } },
  { Global = "BuffOnSpellCastBuildingBlocks", Function = "BBMath", Where = { DestVar = "CooldownResevoir" }, Before = {
    { Function = BBSetVarInTable, Params = { DestVar = "SpentCharge", SrcValue = true } },
  } },
}

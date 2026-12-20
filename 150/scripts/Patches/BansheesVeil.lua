-- NOT RETAIL. BansheesVeil (1.0.0.132 buff script, which still runs on 1.0.0.150 for Banshee's Veil).
-- Patch notes V1.0.0.146: "The following items will now display their cooldown on the item itself, rather than with a buff: ..., Banshee's
-- Veil, Guardian Angel, Sheen, Lich Bane, Trinity Force, ...".
-- Riot's replays (151, 44 pops): when the shield pops, a 45 s SetCooldown on the item's slot, in the same frame as the buff's removal, and
-- no BansheesVeilTimer on the wire (it is Internal in 132 too). The slot is InstanceVars.ItemSlot, given by the item script (Patches/3102.lua);
-- 45 is the script's own BansheesVeilTimer duration.
Patches = {
  { Global = "BuffOnUpdateStatsBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "BansheesVeilTimer" }, Before = {
    { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
      { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 0, SlotNumberVar = "ItemSlot", SlotNumberVarTable = "InstanceVars", Src = 45, BroadcastEvent = false } },
    } },
  } },
}

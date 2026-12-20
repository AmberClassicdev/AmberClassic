-- NOT RETAIL. Banshee's Veil (1.0.0.132 script, which still runs on 1.0.0.150): the BansheesVeil buff it adds learns the item's inventory slot
-- (NextBuffVars.ItemSlot), so the buff can write the slot's cooldown when it fires.
-- Patch notes V1.0.0.146: "The following items will now display their cooldown on the item itself, rather than with a buff: ..., Banshee's
-- Veil, Guardian Angel, Sheen, Lich Bane, Trinity Force, ...".
Patches = {
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "BansheesVeil" }, Count = 1, Before = {
    { Function = BBSetVarInTable, Params = { DestVar = "ItemSlot", DestVarTable = "NextBuffVars", SrcVar = "Slot" } },
  } },
  { Global = "OnActivateBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "BansheesVeil" }, Count = 2, Before = {
    { Function = BBSetVarInTable, Params = { DestVar = "ItemSlot", DestVarTable = "NextBuffVars", SrcVar = "Slot" } },
  } },
}

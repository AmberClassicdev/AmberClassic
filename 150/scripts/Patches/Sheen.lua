-- NOT RETAIL. Sheen (1.0.0.132 buff script, which still runs on 1.0.0.150 for Sheen and Trinity Force).
-- Patch notes V1.0.0.146: "The following items will now display their cooldown on the item itself, rather than with a buff: ..., Banshee's
-- Veil, Guardian Angel, Sheen, Lich Bane, Trinity Force, ...".
-- Riot's replays (150/151, about 3 000 charges): SheenDelay is never sent, and when the charge fires (the buff goes) a 1.5 s SetCooldown is
-- sent on the item's slot. The 132 script shows the delay as a CombatEnchancer SheenDelay on the attack's launch: it becomes Internal, and the
-- charge's own inventory slot (InstanceVars.ItemSlot, given by the item script) gets the 1.5 s cooldown in front of the clear.
-- Reconstruction: the gate itself stays the 132 SheenDelay (1.2 to 1.4 s); only the shown 1.5 is Riot's.
Patches = {
  { Global = "CharOnLaunchAttackBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "SheenDelay" }, Set = { BuffType = BUFF_Internal } },
  { Global = "BuffOnHitUnitBuildingBlocks", Function = "BBSpellBuffClear", Where = { BuffName = "Sheen" }, Count = 2, Before = {
    { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
      { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 0, SlotNumberVar = "ItemSlot", SlotNumberVarTable = "InstanceVars", Src = 1.5, BroadcastEvent = false } },
    } },
  } },
}

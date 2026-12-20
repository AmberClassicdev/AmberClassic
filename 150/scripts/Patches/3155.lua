-- NOT RETAIL. Hexdrinker (1.0.0.132 script: a 300 magic damage shield for 4 seconds) at its 1.0.0.150 figures. Patch notes V1.0.0.136,
-- Items, Hexdrinker: "Shield strength reduced to 250 from 300. Shield duration reduced to 3 seconds from 4."; V1.0.0.138: "Hexdrinker:
-- passive shield duration increased to 5 seconds from 3." The 1.0.0.150 client text says the same (game_item_tooltip_3155: "a shield that
-- absorbs 250 magic damage for 5 seconds (60 second cooldown)").
-- V1.0.0.146: the cooldown shows on the item itself, not as a buff (Patches/Hexdrinker.lua): Riot's replays (151) send a 60 s SetCooldown on
-- the item's slot when the shield is born; it is written in front of the shield's internal timer.
Patches = {
  { Global = "ItemOnPreDamageBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "ShieldHealth", SrcValue = 300 }, Set = { SrcValue = 250 } },
  { Global = "ItemOnPreDamageBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "Hexdrinker" }, Set = { Duration = 5 }, Count = 2 },
  { Global = "ItemOnPreDamageBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "HexdrinkerTimer" }, Count = 2, Before = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 0, SlotNumberVar = "Slot", Src = 60, BroadcastEvent = false } },
  } },
}

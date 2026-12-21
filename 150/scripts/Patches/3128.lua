-- NOT RETAIL. Deathfire Grasp (1.0.0.132 item script) with the second value of its 1.0.0.150 tooltip.
-- The 1.0.0.150 client text prints "@f2@" there and shows 0 until the server sends the value (packet 0x7D, slot of the item).
-- Value: the percentage of current health the active deals, 15 + 5 per 100 ability power (Patches/DeathfireGraspSpell.lua), unrounded, as in
-- Riot's 1.0.0.150/151 replays.
Patches = {
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Append = {
    { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "TooltipAbilityPower" } },
    { Function = BBMath, Params = { Src1Var = "TooltipAbilityPower", Src1Value = 0, Src2Value = 0.05, DestVar = "TooltipBonus", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "TooltipBonus", Src1Value = 0, Src2Value = 15, DestVar = "TooltipBonus", MathOp = MO_ADD } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "TooltipBonus", Index = 2, SlotNumber = 0, SlotNumberVar = "Slot", SlotType = InventorySlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Attacker" } },
  } },
}

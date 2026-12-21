-- NOT RETAIL. Force of Nature (1.0.0.132 item script) with the second value of its 1.0.0.150 tooltip.
-- The 1.0.0.150 client text prints "@f2@" there and shows 0 until the server sends the value (packet 0x7D, slot of the item).
-- Value: 1.75% of maximum health, the five-second total of the 0.35% a second ForceofNature heals, unrounded, as in Riot's 1.0.0.150/151 replays.
Patches = {
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Append = {
    { Function = BBGetPAROrHealth, Params = { DestVar = "TooltipHealth", OwnerVar = "Owner", Function = GetMaxHealth, PARType = PAR_MANA } },
    { Function = BBMath, Params = { Src1Var = "TooltipHealth", Src1Value = 0, Src2Value = 0.0175, DestVar = "TooltipBonus", MathOp = MO_MULTIPLY } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "TooltipBonus", Index = 2, SlotNumber = 0, SlotNumberVar = "Slot", SlotType = InventorySlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Attacker" } },
  } },
}

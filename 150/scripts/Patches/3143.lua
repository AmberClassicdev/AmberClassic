-- NOT RETAIL. Randuin's Omen (1.0.0.132 item script) with the second value of its 1.0.0.150 tooltip.
-- The 1.0.0.150 client text prints "@f2@" there and shows 0 until the server sends the value (packet 0x7D, slot of the item).
-- Value: the duration of the active's slow, 1 + 0.5 x (armor + magic resistance) / 100 seconds (RanduinsOmen SelfExecute), unrounded, as in
-- Riot's 1.0.0.150/151 replays.
Patches = {
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Append = {
    { Function = BBGetArmor, Params = { TargetVar = "Owner", DestVar = "TooltipArmor" } },
    { Function = BBGetSpellBlock, Params = { TargetVar = "Owner", DestVar = "TooltipSpellBlock" } },
    { Function = BBMath, Params = { Src1Var = "TooltipArmor", Src2Var = "TooltipSpellBlock", Src1Value = 0, Src2Value = 0, DestVar = "TooltipBonus", MathOp = MO_ADD } },
    { Function = BBMath, Params = { Src1Var = "TooltipBonus", Src1Value = 0, Src2Value = 100, DestVar = "TooltipBonus", MathOp = MO_DIVIDE } },
    { Function = BBMath, Params = { Src1Var = "TooltipBonus", Src1Value = 0, Src2Value = 0.5, DestVar = "TooltipBonus", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "TooltipBonus", Src1Value = 0, Src2Value = 1, DestVar = "TooltipBonus", MathOp = MO_ADD } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "TooltipBonus", Index = 2, SlotNumber = 0, SlotNumberVar = "Slot", SlotType = InventorySlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Attacker" } },
  } },
}

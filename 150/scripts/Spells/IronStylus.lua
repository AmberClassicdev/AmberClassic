-- NOT RETAIL. Locket of the Iron Solari's active (1.0.0.150): the holder and allied champions within the spell's CastRadius get
-- IronStylusBuff, a 5 second shield of 50 + 10 per holder level; 60 second cooldown. Numbers: the item's description in the 1.0.0.150 client text.
-- Each shielded unit also gets IronStylusCheck for 8 seconds ("Eclipsed", the 1.0.0.150 buff tooltip: shielded again by this item from
-- another ally, the shield is diminished by 50%). Riot's replays (151, the Locket unchanged since 150): Check type 3, 8 s, its own unit
-- as caster, added right after that unit's IronStylusBuff.
SelfExecuteBuildingBlocks = {
  { Function = BBGetSpellEffect, Params = { DestVar = "Radius", SpellName = "IronStylus", DataField = "CastRadius" } },
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Level", Src1Value = 0, Src2Value = 10, DestVar = "Shield", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "Shield", Src1Value = 0, Src2Value = 50, DestVar = "FullShield", MathOp = MO_ADD } },
  { Function = BBMath, Params = { Src1Var = "FullShield", Src1Value = 0, Src2Value = 0.5, DestVar = "HalfShield", MathOp = MO_MULTIPLY } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "ironstylus_cas.troy", Flags = 0, EffectIDVar = "Cast", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Radius", Flags = "AffectFriends AffectHeroes AlwaysSelf ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Shield", DestVarTable = "NextBuffVars", SrcVar = "FullShield" } },
    { Function = BBIfHasBuff, Params = { OwnerVar = "Unit", BuffName = "IronStylusCheck" }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Shield", DestVarTable = "NextBuffVars", SrcVar = "HalfShield" } },
    } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "IronStylusBuff", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 5, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Unit", BuffName = "IronStylusCheck", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1, Duration = 8, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 0, DestVar = "Slot0" } },
  { Function = BBIf, Params = { Src1Var = "Slot0", Value2 = "IronStylus", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 0, Src = 60, BroadcastEvent = false } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 1, DestVar = "Slot1" } },
  { Function = BBIf, Params = { Src1Var = "Slot1", Value2 = "IronStylus", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 1, Src = 60, BroadcastEvent = false } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 2, DestVar = "Slot2" } },
  { Function = BBIf, Params = { Src1Var = "Slot2", Value2 = "IronStylus", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 2, Src = 60, BroadcastEvent = false } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 3, DestVar = "Slot3" } },
  { Function = BBIf, Params = { Src1Var = "Slot3", Value2 = "IronStylus", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 3, Src = 60, BroadcastEvent = false } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 4, DestVar = "Slot4" } },
  { Function = BBIf, Params = { Src1Var = "Slot4", Value2 = "IronStylus", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 4, Src = 60, BroadcastEvent = false } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 5, DestVar = "Slot5" } },
  { Function = BBIf, Params = { Src1Var = "Slot5", Value2 = "IronStylus", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 5, Src = 60, BroadcastEvent = false } },
  } },
}

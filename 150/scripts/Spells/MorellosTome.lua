-- NOT RETAIL. MorellosTome, the active of Morello's Evil Tome (3165). Patch notes V1.0.0.139, Items, Morello's Evil Tome: "Now has a
-- Grievous Wounds active." The 1.0.0.150 client text (game_item_tooltip_3165): "UNIQUE Active: Inflicts target enemy champion with Grievous
-- Wound, causing 50% reduced healing and regeneration for 8 seconds (20 second cooldown)", word for word the active of Executioner's
-- Calling. No release ships this script with its code; the 1.0.0.150 stub carries the globals and the preloads of Executioner's Calling's
-- active (Spells/Mourning: executionerscalling_cas.troy, executionerscalling_tar.troy, internal_50ms, grievouswound). This is that
-- 1.0.0.132 cast under this spell's name: the two particles, Internal_50MS and GrievousWound on the target for 8 seconds, and the 20
-- second cooldown written on the slot that holds the item. Mourning's bleed (4 magic damage a second, the passive of Executioner's Calling)
-- is not part of it: the tooltip of 3165 has no such passive.
TargetExecuteBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "executionersCalling_cas.troy", Flags = 0, EffectIDVar = "part1", BoneName = "root", TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "executionersCalling_tar.troy", Flags = 0, EffectIDVar = "part1", BoneName = "head", TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Target", BuffName = "Internal_50MS", BuffAddType = BUFF_RENEW_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 8, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "GrievousWound", BuffAddType = BUFF_RENEW_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1, Duration = 8, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false } },
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "name", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, OwnerVar = "Owner", Function = GetSlotSpellName } },
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "name1", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, OwnerVar = "Owner", Function = GetSlotSpellName } },
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "name2", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, OwnerVar = "Owner", Function = GetSlotSpellName } },
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "name3", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, OwnerVar = "Owner", Function = GetSlotSpellName } },
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "name4", SpellSlotValue = 4, SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, OwnerVar = "Owner", Function = GetSlotSpellName } },
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "name5", SpellSlotValue = 5, SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, OwnerVar = "Owner", Function = GetSlotSpellName } },
  { Function = BBIf, Params = { Src1Var = "name", Value2 = "MorellosTome", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 20, SlotNumber = 0, SlotType = InventorySlots, SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner" } },
  } },
  { Function = BBIf, Params = { Src1Var = "name1", Value2 = "MorellosTome", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 20, SlotNumber = 1, SlotType = InventorySlots, SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner" } },
  } },
  { Function = BBIf, Params = { Src1Var = "name2", Value2 = "MorellosTome", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 20, SlotNumber = 2, SlotType = InventorySlots, SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner" } },
  } },
  { Function = BBIf, Params = { Src1Var = "name3", Value2 = "MorellosTome", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 20, SlotNumber = 3, SlotType = InventorySlots, SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner" } },
  } },
  { Function = BBIf, Params = { Src1Var = "name4", Value2 = "MorellosTome", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 20, SlotNumber = 4, SlotType = InventorySlots, SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner" } },
  } },
  { Function = BBIf, Params = { Src1Var = "name5", Value2 = "MorellosTome", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 20, SlotNumber = 5, SlotType = InventorySlots, SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner" } },
  } },
}

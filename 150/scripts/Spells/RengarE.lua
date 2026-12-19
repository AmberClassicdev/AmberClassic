-- Rengar, Bola Strike (E), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- In 1.0.0.150 the bola is a sub-spell of Rengar: RengarEFinal (Data*ExtraSpell4, extra slot 3, missile RengarEMissile) or, with five
-- Ferocity, RengarEFinalMAX (Data*ExtraSpell5, extra slot 4, missile RengarEMaxMissile). RengarE itself has no missile of its own
-- (missing_instant.troy): at the end of its cast it throws one of the two at the target. What the bola does is in those two files.
TargetExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
  { Function = BBIf, Params = { Src1Var = "Empowered", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellCast, Params = { CasterVar = "Attacker", TargetVar = "Target", PosVar = "Target", EndPosVar = "Target",
        OverrideCastPosition = false, SlotNumber = 4, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
        OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
        UpdateAutoAttackTimer = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellCast, Params = { CasterVar = "Attacker", TargetVar = "Target", PosVar = "Target", EndPosVar = "Target",
        OverrideCastPosition = false, SlotNumber = 3, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
        OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
        UpdateAutoAttackTimer = false } },
  } },
  { Function = BBSetVarInTable, Params = { DestVar = "Empowered", DestVarTable = "CharVars", SrcValue = 0 } },
}

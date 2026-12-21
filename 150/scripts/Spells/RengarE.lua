-- Rengar, Bola Strike (E), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- In 1.0.0.150 the bola is a sub-spell of Rengar: RengarEFinal (Data*ExtraSpell4, extra slot 3, missile RengarEMissile) or, with five
-- Ferocity, RengarEFinalMAX (Data*ExtraSpell5, extra slot 4, missile RengarEMaxMissile). RengarE itself has no missile of its own
-- (missing_instant.troy): at the end of its cast it throws one of the two at the target. What the bola does is in those two files.
SelfExecuteBuildingBlocks = {
  -- Empowered cast: each basic ability gets back what was left of its cooldown (CharScriptRengar.lua, RengarManager.lua).
  { Function = BBIf, Params = { Src1Var = "RestoreBasic", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "RestoreBasic", DestVarTable = "CharVars", SrcValue = 0 } },
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "BasicReady0", Src1VarTable = "CharVars", Src2Var = "Now", Src1Value = 0, Src2Value = 0, DestVar = "Left",
        MathOp = MO_SUBTRACT } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Left", SlotNumber = 0, SlotType = SpellSlots,
        SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
    { Function = BBMath, Params = { Src1Var = "BasicReady1", Src1VarTable = "CharVars", Src2Var = "Now", Src1Value = 0, Src2Value = 0, DestVar = "Left",
        MathOp = MO_SUBTRACT } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Left", SlotNumber = 1, SlotType = SpellSlots,
        SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
    { Function = BBMath, Params = { Src1Var = "BasicReady2", Src1VarTable = "CharVars", Src2Var = "Now", Src1Value = 0, Src2Value = 0, DestVar = "Left",
        MathOp = MO_SUBTRACT } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Left", SlotNumber = 2, SlotType = SpellSlots,
        SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
  } },
}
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

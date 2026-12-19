-- Lulu, Glitterlance (Q), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Lulu and Pix each fire a lance toward the target point (LuluQMissile from Lulu, Data*ExtraSpell2: extra slot 1; LuluQMissileTwo from Pix,
-- extra slot 2). An enemy is hit once per cast: Effect1 + Coefficient * AP magic damage and a slow of Effect2 % that fades over Effect3
-- seconds (LuluQSlow). Effect4 (0.5) is not used: no source says what it is.
-- Reconstruction (RiotZed 4.17, MIT): one hit per enemy for the two lances, and the fading slow.
SelfExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "TargetPos", EndPosVar = "TargetPos",
      OverrideCastPosition = false, SlotNumber = 1, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
      OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "Pix", SrcVar = "Pix", SrcVarTable = "CharVars" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Pix", PositionVar = "PixPos" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "TargetPos", EndPosVar = "TargetPos",
      OverrideCastPosition = true, OverrideCastPosVar = "PixPos", SlotNumber = 2, SlotType = ExtraSlots, OverrideForceLevel = 0,
      OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false,
      ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
}

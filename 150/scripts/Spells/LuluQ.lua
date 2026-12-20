-- Lulu, Glitterlance (Q), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Lulu and Pix each fire a lance toward the target point (LuluQMissile from Lulu, Data*ExtraSpell2: extra slot 1; LuluQMissileTwo from Pix,
-- extra slot 2). An enemy is hit once per cast: Effect1 + Coefficient * AP magic damage and a slow of Effect2 % that fades over Effect3
-- seconds (LuluQSlow). Effect4 (0.5) is not used: no source says what it is.
-- Reconstruction (RiotZed 4.17, MIT): one hit per enemy for the two lances, and the fading slow.
-- Order and form are Riot's (1.0.0.150/151 replays, 226 casts): Pix turns (0x4D) and its lance leaves first, as a missile fired
-- without casting from Pix's position (0x3A, flag 0x08); then Lulu turns and her lance leaves. Riot announced her lance as a cast
-- answer (0xB2 LuluQMissile, cast time 0.25, total 1.0); here it is a missile packet like Pix's, the form this server gives a line
-- child. Riot sent three FaceDirection packets on Pix (226 casts): the first the way Lulu casts (from Lulu's position to the target point),
-- the second and third, identical, from Pix's own position, the way its lance leaves (FromVar150: NOT RETAIL parameter). Riot's turns of this cast (Pix and Lulu) carry the 150 doLerp bit,
-- lerp time 0 (DoLerp150; 1.0.0.151 replays: 209 of Pix's 585 turns, those of the casts, and 32 of Lulu's 46); the turns at Lulu's attacks
-- do not.
SelfExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Pix", SrcVar = "Pix", SrcVarTable = "CharVars" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Pix", PositionVar = "PixPos" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "OwnerPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Pix", LocationVar = "TargetPos", FromVar150 = "OwnerPos", DoLerp150 = true } },
  { Function = BBFaceDirection, Params = { TargetVar = "Pix", LocationVar = "TargetPos", DoLerp150 = true } },
  { Function = BBFaceDirection, Params = { TargetVar = "Pix", LocationVar = "TargetPos", DoLerp150 = true } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "TargetPos", EndPosVar = "TargetPos",
      OverrideCastPosition = true, OverrideCastPosVar = "PixPos", SlotNumber = 2, SlotType = ExtraSlots, OverrideForceLevel = 0,
      OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false,
      ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos", DoLerp150 = true } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "TargetPos", EndPosVar = "TargetPos",
      OverrideCastPosition = false, SlotNumber = 1, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
      OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false } },
}

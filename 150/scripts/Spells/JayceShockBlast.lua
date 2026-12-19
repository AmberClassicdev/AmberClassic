-- NOT RETAIL. Shock Blast, 1.0.0.150 (Jayce released in 1.0.0.140). The globals are the 150 file's. Jayce fires JayceShockBlastMis
-- (ExtraSpell1, extra slot 0) toward the clicked point, 1050 out (the wiki's range, as the RiotZed public source uses it; the spell's
-- CastRange is 25000). The orb explodes on the first enemy it hits or at the end of its path (JayceShockBlastMis.lua). The faster, longer,
-- stronger orb fired through an Acceleration Gate (JayceShockBlastWallMis) is not written.
SelfExecuteBuildingBlocks = {
  {Function = BBGetCastSpellTargetPos, Params = {DestVar = "TargetPos"}},
  {Function = BBFaceDirection, Params = {TargetVar = "Owner", LocationVar = "TargetPos"}},
  {Function = BBGetPointByUnitFacingOffset, Params = {UnitVar = "Owner", Distance = 1050, OffsetAngle = 0, PositionVar = "ShotPos"}},
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBSetVarInTable, Params = {DestVar = "JayceShockBlastDone", DestVarTable = "CharVars", SrcValue = false}},
  {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Nothing", PosVar = "ShotPos", EndPosVar = "ShotPos",
    OverrideCastPosition = false, SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
    OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
    UpdateAutoAttackTimer = false}},
}

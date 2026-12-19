-- NOT RETAIL. Void Spike, 1.0.0.150 (Kha'Zix released in 1.0.0.148). The globals are the 150 file's. Kha'Zix fires KhazixWMissile
-- (ExtraSpell1, extra slot 0) toward the clicked point, as far as the missile's cast range; the spike explodes on the first enemy it hits
-- (KhazixWMissile.lua). The evolved three-spike cone (KhazixWLong, Spike Racks) is not written.
SelfExecuteBuildingBlocks = {
  {Function = BBGetCastSpellTargetPos, Params = {DestVar = "TargetPos"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Reach", DataField = "CastRange", SpellName = "KhazixWMissile"}},
  {Function = BBFaceDirection, Params = {TargetVar = "Owner", LocationVar = "TargetPos"}},
  {Function = BBGetPointByUnitFacingOffset, Params = {UnitVar = "Owner", Distance = 0, DistanceVar = "Reach", OffsetAngle = 0, PositionVar = "SpikePos"}},
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Nothing", PosVar = "SpikePos", EndPosVar = "SpikePos",
    OverrideCastPosition = false, SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
    OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
    UpdateAutoAttackTimer = false}},
}

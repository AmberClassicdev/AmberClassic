-- NOT RETAIL. Hate Spike, 1.0.0.150 (kit remade in 1.0.0.143). The globals are the 150 file's. Evelynn fires HateSpikeLineMissile (ExtraSpell4,
-- extra slot 3) toward a nearby enemy within EvelynnQ's cast radius: the closest one she marked with an attack in the last 4 s
-- (EvelynnHateSpikeMarker, see EvelynnPassive), else the closest enemy. The spike flies the missile's own cast range; its hit is in
-- HateSpikeLineMissile.lua. Neither the target rule beyond "prioritizes recently attacked targets" nor a champion priority is in a source.
local Enemies = "AffectEnemies AffectNeutral AffectMinions AffectHeroes "
CanCastBuildingBlocks = {
  {Function = BBGetSpellEffect, Params = {DestVar = "Radius", DataField = "CastRadius", SpellName = "EvelynnQ"}},
  {Function = BBSetReturnValue, Params = {SrcValue = false}},
  {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Radius", Flags = Enemies,
    IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
    {Function = BBSetReturnValue, Params = {SrcValue = true}},
  }},
}
SelfExecuteBuildingBlocks = {
  {Function = BBGetSpellEffect, Params = {DestVar = "Radius", DataField = "CastRadius", SpellName = "EvelynnQ"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Reach", DataField = "CastRange", SpellName = "HateSpikeLineMissile"}},
  {Function = BBSetVarInTable, Params = {DestVar = "Found", SrcValue = false}},
  {Function = BBForNClosestUnitsInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Radius", Flags = Enemies,
    IteratorVar = "Unit", MaximumUnitsToPick = 1, BuffNameFilter = "EvelynnHateSpikeMarker", InclusiveBuffFilter = true}, SubBlocks = {
    {Function = BBGetUnitPosition, Params = {UnitVar = "Unit", PositionVar = "AimPos"}},
    {Function = BBSetVarInTable, Params = {DestVar = "Found", SrcValue = true}},
  }},
  {Function = BBIf, Params = {Src1Var = "Found", Value2 = false, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBForNClosestUnitsInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Radius", Flags = Enemies,
      IteratorVar = "Unit", MaximumUnitsToPick = 1, InclusiveBuffFilter = true}, SubBlocks = {
      {Function = BBGetUnitPosition, Params = {UnitVar = "Unit", PositionVar = "AimPos"}},
      {Function = BBSetVarInTable, Params = {DestVar = "Found", SrcValue = true}},
    }},
  }},
  {Function = BBIf, Params = {Src1Var = "Found", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBFaceDirection, Params = {TargetVar = "Owner", LocationVar = "AimPos"}},
    {Function = BBGetPointByUnitFacingOffset, Params = {UnitVar = "Owner", Distance = 0, DistanceVar = "Reach", OffsetAngle = 0, PositionVar = "SpikePos"}},
    {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel}},
    {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Nothing", PosVar = "SpikePos", EndPosVar = "SpikePos",
      OverrideCastPosition = false, SlotNumber = 3, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
      OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false}},
  }},
}

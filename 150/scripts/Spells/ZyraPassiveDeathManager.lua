-- Zyra, Rise of the Thorns: the thorn where she fell, which fires after 2 s (see ZyraPassiveDeathDisplay.lua). NOT RETAIL: written for
-- Amberline.
OnBuffDeactivateBuildingBlocks = {
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "ThornPos" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Range", SpellName = "ZyraPassiveDeathMissile", DataField = "CastRange" } },
  { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "ThornPos", Range = 0, RangeVar = "Range",
      Flags = "AffectEnemies AffectHeroes ", IteratorVar = "Unit", MaximumUnitsToPick = 1 }, SubBlocks = {
    { Function = BBGetUnitPosition, Params = { UnitVar = "Unit", PositionVar = "UnitPos" } },
    { Function = BBSpellCast, Params = { CasterVar = "Attacker", TargetVar = "Nothing", PosVar = "UnitPos", EndPosVar = "UnitPos",
        OverrideCastPosition = true, OverrideCastPosVar = "ThornPos", SlotNumber = 5, SlotType = ExtraSlots, OverrideForceLevel = 1,
        OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
        UpdateAutoAttackTimer = false } },
  } },
}

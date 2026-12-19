-- Nautilus, Dredge Line (Q), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Nautilus throws his anchor in a line (NautilusAnchorDragMissile, Data*ExtraSpell1: extra slot 0) up to CastRangeDisplayOverride.
-- The first enemy hit takes Effect1 + Coefficient * AP magic damage and Nautilus and the enemy are pulled together, meeting halfway. When
-- the anchor strikes terrain instead, Nautilus pulls himself to it and the spell's cooldown is cut by Effect3 % (release text).
-- The terrain is found here, before the throw: the line is walked in steps of 25 units and the anchor flies to the first point that is
-- not pathable (Reconstruction: the retail missile's own wall test is not known).
SelfExecuteBuildingBlocks = {
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Range", DataField = "CastRangeDisplayOverride" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Step", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Scanning", SrcValue = 1 } },
  { Function = BBSetVarInTable, Params = { DestVar = "AnchorWall", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "AnchorHit", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBWhile, Params = { Src1Var = "Scanning", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Step", Src1Value = 0, Src2Value = 25, DestVar = "Step", MathOp = MO_ADD } },
    { Function = BBIf, Params = { Src1Var = "Step", Src2Var = "Range", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Step", SrcVar = "Range" } },
      { Function = BBSetVarInTable, Params = { DestVar = "Scanning", SrcValue = 0 } },
    } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Step", OffsetAngle = 0,
        PositionVar = "EndPos" } },
    { Function = BBIsPathable, Params = { DestPosVar = "EndPos", ResultVar = "Open" } },
    { Function = BBIf, Params = { Src1Var = "Open", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Scanning", SrcValue = 0 } },
      { Function = BBSetVarInTable, Params = { DestVar = "AnchorWall", DestVarTable = "CharVars", SrcValue = 1 } },
    } },
  } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "AnchorStart", PositionVarTable = "CharVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "AnchorLength", DestVarTable = "CharVars", SrcVar = "Step" } },
  { Function = BBSetVarInTable, Params = { DestVar = "AnchorEnd", DestVarTable = "CharVars", SrcVar = "EndPos" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "EndPos", EndPosVar = "EndPos",
      OverrideCastPosition = false, SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
      OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false } },
}
-- Nautilus's own pull (to the meeting point, or to the wall). Speed 1300 is a Reconstruction.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Destination", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Destination", SrcVar = "Destination", SrcVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "Destination", Speed = 1300, Gravity = 0, MoveBackBy = 0,
      MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION,
      IdealDistance = 0 } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanMove } },
}
BuffOnMoveEndBuildingBlocks = {
  { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
}

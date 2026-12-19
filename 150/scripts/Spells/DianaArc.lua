-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Crescent Strike: Diana throws a bolt of lunar energy along an arc to the target point (clamped to 830, the wiki's 2012 range).
-- The bolt is DianaArcThrow, a circle missile (CastType 4): Reconstruction, the arc's centre is taken so that the bolt turns 90 degrees
-- from Diana to the point, counter-clockwise (DianaArcThrow's CircleMissileAngularVelocity is positive); the bolt explodes where it reaches
-- the point. The damage is DianaArc's Effect1 (70/110/150/190/230) + Coefficient (0.7) ability power; every enemy hit is lit by
-- Moonlight for Effect4 (3) seconds.
SelfExecuteBuildingBlocks = {
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "TargetPos", DestVar = "Distance" } },
  -- 830: Crescent Strike's range on the wiki (2012); the record's CastRange is 25000.
  { Function = BBMath, Params = { Src1Var = "Distance", Src1Value = 0, Src2Value = 830, MathOp = MO_MIN, DestVar = "Distance" } },
  { Function = BBMath, Params = { Src1Var = "Distance", Src1Value = 0, Src2Value = 100, MathOp = MO_MAX, DestVar = "Distance" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Distance", OffsetAngle = 0, PositionVar = "EndPos" } },
  -- A 90 degree arc: the centre is Distance / sqrt(2) away, 45 degrees to the left of the throw.
  { Function = BBMath, Params = { Src1Var = "Distance", Src1Value = 0, Src2Value = 0.70710678, MathOp = MO_MULTIPLY, DestVar = "Radius" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Radius", OffsetAngle = -45, PositionVar = "Center" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "DianaArcEnd", SrcVar = "EndPos" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "CharVars", DestVar = "Damage", Effect = 1, SpellName = "DianaArc" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "CharVars", DestVar = "MoonlightDuration", Effect = 4, SpellName = "DianaArc" } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 1, SpellName = "DianaArc" } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower" } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "Damage" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", PosVar = "Center", EndPosVar = "Center", SlotType = ExtraSlots, SlotNumber = 0, OverrideCastPosition = false, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
}

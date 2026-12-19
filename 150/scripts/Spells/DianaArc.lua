-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Crescent Strike: Diana throws a bolt of lunar energy along an arc to the target point, where it explodes. The arc is the one the
-- client draws while aiming: a circle of radius 480 (DianaArc's record, key feb6558d) through Diana and the point, the point no further
-- than the record's TargeterConstrainedToRange (830). The bolt is DianaArcThrow (ExtraSpell1), a circle missile (CastType 4,
-- CircleMissileAngularVelocity 3.5, so it flies the shorter arc counter-clockwise round the centre BBGetOrbitCenter150 gives).
-- Two trails fly with it, on a wider and a tighter arc between the same two points: DianaArcThrowInner.. and DianaArcThrowOuter.. (their
-- missile effect is Diana_Q_trail.troy; they hit nothing). The client has five pairs, each with its own angular velocity; only
-- DianaArcThrow and DianaArcThrowOuter have a slot (ExtraSpell1 and ExtraSpell7), so the script names the pair in those two slots for the
-- cast. Which pair flies for which distance, and on which radius, is the RiotZed 4.17 kit's table (read from 4.17 games): with it the
-- 150 angular velocities bring each trail to the point when the bolt gets there (checked for the five pairs).
-- The damage is DianaArc's Effect1 (70/110/150/190/230) + Coefficient (0.7) ability power; every enemy hit is lit by Moonlight for
-- Effect4 (3) seconds. Reconstruction: a throw at less than 100 goes 100 ahead.
SelfExecuteBuildingBlocks = {
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "TargetPos", DestVar = "Distance" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "MaxRange", Effect = 0, DataField = "TargeterConstrainedToRange", SpellName = "DianaArc" } },
  { Function = BBMath, Params = { Src1Var = "Distance", Src1Value = 0, Src2Var = "MaxRange", Src2Value = 0, MathOp = MO_MIN, DestVar = "Distance" } },
  { Function = BBMath, Params = { Src1Var = "Distance", Src1Value = 0, Src2Value = 100, MathOp = MO_MAX, DestVar = "Distance" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Distance", OffsetAngle = 0, PositionVar = "EndPos" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "DianaArcEnd", SrcVar = "EndPos" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "CharVars", DestVar = "Damage", Effect = 1, SpellName = "DianaArc" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "CharVars", DestVar = "MoonlightDuration", Effect = 4, SpellName = "DianaArc" } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 1, SpellName = "DianaArc" } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower" } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "Damage" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Trails", SrcValue = false } },
  { Function = BBIf, Params = { Src1Var = "Trails", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Distance", Value2 = 737, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Trails", SrcValue = true } },
      { Function = BBSetSpell, Params = { SlotNumber = 0, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DianaArcThrowInner", TargetVar = "Owner" } },
      { Function = BBGetOrbitCenter150, Params = { UnitVar = "Owner", EndVar = "EndPos", Radius = 550, PositionVar = "InnerCenter" } },
      { Function = BBSpellCast, Params = { CasterVar = "Owner", PosVar = "InnerCenter", EndPosVar = "InnerCenter", SlotType = ExtraSlots, SlotNumber = 0, OverrideCastPosition = false, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
      { Function = BBSetSpell, Params = { SlotNumber = 6, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DianaArcThrowOuter", TargetVar = "Owner" } },
      { Function = BBGetOrbitCenter150, Params = { UnitVar = "Owner", EndVar = "EndPos", Radius = 445, PositionVar = "OuterCenter" } },
      { Function = BBSpellCast, Params = { CasterVar = "Owner", PosVar = "OuterCenter", EndPosVar = "OuterCenter", SlotType = ExtraSlots, SlotNumber = 6, OverrideCastPosition = false, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Trails", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Distance", Value2 = 675, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Trails", SrcValue = true } },
      { Function = BBSetSpell, Params = { SlotNumber = 0, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DianaArcThrowInner2", TargetVar = "Owner" } },
      { Function = BBGetOrbitCenter150, Params = { UnitVar = "Owner", EndVar = "EndPos", Radius = 570, PositionVar = "InnerCenter" } },
      { Function = BBSpellCast, Params = { CasterVar = "Owner", PosVar = "InnerCenter", EndPosVar = "InnerCenter", SlotType = ExtraSlots, SlotNumber = 0, OverrideCastPosition = false, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
      { Function = BBSetSpell, Params = { SlotNumber = 6, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DianaArcThrowOuter2", TargetVar = "Owner" } },
      { Function = BBGetOrbitCenter150, Params = { UnitVar = "Owner", EndVar = "EndPos", Radius = 380, PositionVar = "OuterCenter" } },
      { Function = BBSpellCast, Params = { CasterVar = "Owner", PosVar = "OuterCenter", EndPosVar = "OuterCenter", SlotType = ExtraSlots, SlotNumber = 6, OverrideCastPosition = false, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Trails", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Distance", Value2 = 545, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Trails", SrcValue = true } },
      { Function = BBSetSpell, Params = { SlotNumber = 0, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DianaArcThrowInner3", TargetVar = "Owner" } },
      { Function = BBGetOrbitCenter150, Params = { UnitVar = "Owner", EndVar = "EndPos", Radius = 600, PositionVar = "InnerCenter" } },
      { Function = BBSpellCast, Params = { CasterVar = "Owner", PosVar = "InnerCenter", EndPosVar = "InnerCenter", SlotType = ExtraSlots, SlotNumber = 0, OverrideCastPosition = false, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
      { Function = BBSetSpell, Params = { SlotNumber = 6, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DianaArcThrowOuter3", TargetVar = "Owner" } },
      { Function = BBGetOrbitCenter150, Params = { UnitVar = "Owner", EndVar = "EndPos", Radius = 350, PositionVar = "OuterCenter" } },
      { Function = BBSpellCast, Params = { CasterVar = "Owner", PosVar = "OuterCenter", EndPosVar = "OuterCenter", SlotType = ExtraSlots, SlotNumber = 6, OverrideCastPosition = false, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Trails", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Distance", Value2 = 395, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Trails", SrcValue = true } },
      { Function = BBSetSpell, Params = { SlotNumber = 0, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DianaArcThrowInner4", TargetVar = "Owner" } },
      { Function = BBGetOrbitCenter150, Params = { UnitVar = "Owner", EndVar = "EndPos", Radius = 620, PositionVar = "InnerCenter" } },
      { Function = BBSpellCast, Params = { CasterVar = "Owner", PosVar = "InnerCenter", EndPosVar = "InnerCenter", SlotType = ExtraSlots, SlotNumber = 0, OverrideCastPosition = false, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
      { Function = BBSetSpell, Params = { SlotNumber = 6, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DianaArcThrowOuter4", TargetVar = "Owner" } },
      { Function = BBGetOrbitCenter150, Params = { UnitVar = "Owner", EndVar = "EndPos", Radius = 300, PositionVar = "OuterCenter" } },
      { Function = BBSpellCast, Params = { CasterVar = "Owner", PosVar = "OuterCenter", EndPosVar = "OuterCenter", SlotType = ExtraSlots, SlotNumber = 6, OverrideCastPosition = false, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Trails", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Distance", Value2 = 0, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Trails", SrcValue = true } },
      { Function = BBSetSpell, Params = { SlotNumber = 0, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DianaArcThrowInner5", TargetVar = "Owner" } },
      { Function = BBGetOrbitCenter150, Params = { UnitVar = "Owner", EndVar = "EndPos", Radius = 640, PositionVar = "InnerCenter" } },
      { Function = BBSpellCast, Params = { CasterVar = "Owner", PosVar = "InnerCenter", EndPosVar = "InnerCenter", SlotType = ExtraSlots, SlotNumber = 0, OverrideCastPosition = false, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
      { Function = BBSetSpell, Params = { SlotNumber = 6, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DianaArcThrowOuter5", TargetVar = "Owner" } },
      { Function = BBGetOrbitCenter150, Params = { UnitVar = "Owner", EndVar = "EndPos", Radius = 230, PositionVar = "OuterCenter" } },
      { Function = BBSpellCast, Params = { CasterVar = "Owner", PosVar = "OuterCenter", EndPosVar = "OuterCenter", SlotType = ExtraSlots, SlotNumber = 6, OverrideCastPosition = false, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
    } },
  } },
  { Function = BBSetSpell, Params = { SlotNumber = 0, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DianaArcThrow", TargetVar = "Owner" } },
  { Function = BBSetSpell, Params = { SlotNumber = 6, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DianaArcThrowOuter", TargetVar = "Owner" } },
  { Function = BBGetOrbitCenter150, Params = { UnitVar = "Owner", EndVar = "EndPos", Radius = 480, PositionVar = "Center" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", PosVar = "Center", EndPosVar = "Center", SlotType = ExtraSlots, SlotNumber = 0, OverrideCastPosition = false, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
}

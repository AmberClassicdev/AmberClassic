-- NOT RETAIL. Olaf's Undertow cast, 1.0.0.150. In 1.0.0.132 the Q slot was OlafAxeThrow itself, and CharScriptOlaf's CharOnSpellCast gave
-- Olaf the OlafAxeThrow buff (the axe's landing and facing points) when that spell was cast. In 150 the slot holds OlafAxeThrowCast and the
-- axe is the extra spell OlafAxeThrow (ExtraSpell1); the client file keeps no block. This cast does what the 132 character script did for the
-- old slot, then fires OlafAxeThrow (extra slot 0) at the point: the 132 OlafAxeThrow script still flies the axe, hits, slows and drops
-- the axe (OlafAxe) where it lands. The landing point is 50 past the clicked point, as in 132.
SelfExecuteBuildingBlocks = {
  {Function = BBGetCastSpellTargetPos, Params = {DestVar = "TargetPos"}},
  {Function = BBDistanceBetweenObjectAndPoint, Params = {DestVar = "Distance", ObjectVar = "Owner", PointVar = "TargetPos"}},
  {Function = BBMath, Params = {Src2Var = "Distance", Src1Value = 50, Src2Value = 0, DestVar = "Distance", MathOp = MO_ADD}},
  {Function = BBFaceDirection, Params = {TargetVar = "Owner", LocationVar = "TargetPos"}},
  {Function = BBGetPointByUnitFacingOffset, Params = {UnitVar = "Owner", Distance = 0, DistanceVar = "Distance", OffsetAngle = 0, PositionVar = "FacingPos"}},
  {Function = BBSetVarInTable, Params = {DestVar = "FacingPos", DestVarTable = "NextBuffVars", SrcVar = "FacingPos"}},
  {Function = BBSetVarInTable, Params = {DestVar = "TargetPos", DestVarTable = "NextBuffVars", SrcVar = "TargetPos"}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "OlafAxeThrow", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars", TickRate = 0,
    CanMitigateDuration = false}},
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Nothing", PosVar = "TargetPos", EndPosVar = "TargetPos",
    OverrideCastPosition = false, SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
    OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
    UpdateAutoAttackTimer = false}},
}

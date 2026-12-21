-- NOT RETAIL. Olaf's Undertow cast, 1.0.0.150. In 1.0.0.132 the Q slot was OlafAxeThrow itself, and CharScriptOlaf's CharOnSpellCast gave
-- Olaf the OlafAxeThrow buff (the axe's landing and facing points) when that spell was cast. In 150 the slot holds OlafAxeThrowCast and the
-- axe is the extra spell OlafAxeThrow (ExtraSpell1); the client file keeps no block. This cast does what the 132 character script did for the
-- old slot, then casts OlafAxeThrow (extra slot 0) at the point: the 132 OlafAxeThrow script still flies the axe, hits, slows and drops
-- the axe (OlafAxe) where it lands. The landing point is 50 past the clicked point, as in 132.
-- OlafAxeThrowCast is an Instacast in the 150 data (Flags 0x5C404), so this runs at the click. Riot's 1.0.0.150/151 servers announced the
-- child in the same frame as the slot cast (0xB2 OlafAxeThrow, slot 42, flags 0x04 = isForceCastingOrChannelling, designer cast time 0.25,
-- total 1.0: 37 casts in 150 replays, 426 in 151), and the slow reached the first unit 0.55-0.66 s after the click: the axe leaves after
-- the child's own windup. The cast is therefore not FireWithoutCasting (which threw the axe at the click, with no windup) but
-- ForceCastingOrChannelling, as Riot's flags show.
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
    OverrideCoolDownCheck = true, FireWithoutCasting = false, UseAutoAttackSpell = false, ForceCastingOrChannelling = true,
    UpdateAutoAttackTimer = false}},
}

-- NOT RETAIL. KhazixELong: Leap once Wings is evolved, 1.0.0.150. The cast part of KhazixE.lua: the reach is this spell's own
-- CastRangeDisplayOverride (900 in the 150 data), and the landing is KhazixE's buff (KhazixE.lua). The cooldown reset on a champion kill or
-- assist is in KhazixPassive.lua.
SelfExecuteBuildingBlocks = {
  {Function = BBGetCastSpellTargetPos, Params = {DestVar = "TargetPos"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Reach", DataField = "CastRangeDisplayOverride"}},
  {Function = BBDistanceBetweenObjectAndPoint, Params = {DestVar = "Distance", ObjectVar = "Owner", PointVar = "TargetPos"}},
  {Function = BBFaceDirection, Params = {TargetVar = "Owner", LocationVar = "TargetPos"}},
  {Function = BBIf, Params = {Src1Var = "Distance", Src2Var = "Reach", CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBGetPointByUnitFacingOffset, Params = {UnitVar = "Owner", Distance = 0, DistanceVar = "Reach", OffsetAngle = 0, PositionVar = "TargetPos"}},
    {Function = BBSetVarInTable, Params = {DestVar = "Distance", SrcVar = "Reach"}},
  }},
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", DestVarTable = "NextBuffVars", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION,
    SlotType = SpellSlots, OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixE", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
  {Function = BBMove, Params = {UnitVar = "Owner", TargetVar = "TargetPos", Speed = 1210, Gravity = 40, MoveBackBy = 0,
    MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 0,
    IdealDistanceVar = "Distance"}},
}

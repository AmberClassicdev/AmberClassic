-- NOT RETAIL. KhazixELong: Leap once Wings is evolved, 1.0.0.150. The cast part of KhazixE.lua: the reach is this spell's own
-- CastRangeDisplayOverride (900 in the 150 data), and the landing is KhazixE's buff (KhazixE.lua). The cooldown reset on a champion kill or
-- assist is in KhazixPassive.lua.
-- The KhazixELong record is an instant cast (SpellData Flags bit 2): the client does not play the take-off clip by itself, so the script
-- plays Spell3_evo at the cast (the evolved clip of the 150 animation file; RiotZed 4.17 traffic plays Spell3, or Spell3_evo once Wings is evolved).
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
  {Function = BBGetGameTime, Params = {SecondsVar = "Now"}},
  -- Riot's 1.0.0.150/151 server (278 leaps of KhazixE and KhazixELong in the replays, WaypointGroupWithSpeed 0x61) picks the speed and the
  -- gravity by the leap's length: under 100 400/480, under 150 800/240, under 245 975/125, under 350 1025/100, under 445 1100/80,
  -- under 525 1200/65, else 1200/40 (the edges are the middles between the shortest and longest leaps of each band; 525 is a choice
  -- between 519 and 533). Before: always 1210/40, so a short leap had almost no arc.
  {Function = BBIf, Params = {Src1Var = "Distance", Value2 = 100, CompareOp = CO_LESS_THAN}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "LeapSpeed", SrcValue = 400}},
    {Function = BBSetVarInTable, Params = {DestVar = "LeapGravity", SrcValue = 480}},
  }},
  {Function = BBElseIf, Params = {Src1Var = "Distance", Value2 = 150, CompareOp = CO_LESS_THAN}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "LeapSpeed", SrcValue = 800}},
    {Function = BBSetVarInTable, Params = {DestVar = "LeapGravity", SrcValue = 240}},
  }},
  {Function = BBElseIf, Params = {Src1Var = "Distance", Value2 = 245, CompareOp = CO_LESS_THAN}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "LeapSpeed", SrcValue = 975}},
    {Function = BBSetVarInTable, Params = {DestVar = "LeapGravity", SrcValue = 125}},
  }},
  {Function = BBElseIf, Params = {Src1Var = "Distance", Value2 = 350, CompareOp = CO_LESS_THAN}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "LeapSpeed", SrcValue = 1025}},
    {Function = BBSetVarInTable, Params = {DestVar = "LeapGravity", SrcValue = 100}},
  }},
  {Function = BBElseIf, Params = {Src1Var = "Distance", Value2 = 445, CompareOp = CO_LESS_THAN}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "LeapSpeed", SrcValue = 1100}},
    {Function = BBSetVarInTable, Params = {DestVar = "LeapGravity", SrcValue = 80}},
  }},
  {Function = BBElseIf, Params = {Src1Var = "Distance", Value2 = 525, CompareOp = CO_LESS_THAN}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "LeapSpeed", SrcValue = 1200}},
    {Function = BBSetVarInTable, Params = {DestVar = "LeapGravity", SrcValue = 65}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "LeapSpeed", SrcValue = 1200}},
    {Function = BBSetVarInTable, Params = {DestVar = "LeapGravity", SrcValue = 40}},
  }},
  {Function = BBMath, Params = {Src1Var = "Distance", Src2Var = "LeapSpeed", Src1Value = 0, Src2Value = 0, DestVar = "Travel", MathOp = MO_DIVIDE}},
  {Function = BBMath, Params = {Src1Var = "Travel", Src1Value = 0, Src2Value = 0.2, DestVar = "Travel", MathOp = MO_SUBTRACT}},
  {Function = BBMath, Params = {Src1Var = "Now", Src2Var = "Travel", Src1Value = 0, Src2Value = 0, DestVar = "LandingClip", DestVarTable = "NextBuffVars",
    MathOp = MO_ADD}},
  {Function = BBPlayAnimation, Params = {AnimationName = "Spell3_evo", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false}},
  -- Riot's 1.0.0.150/151 server launched KhazixEInvisMissile (ExtraSpell6, Empty.troy, speed 1000) from Kha'Zix toward the leap's point at the
  -- cast of every KhazixE and KhazixELong (141 of 141 in the replays), with no cast answer of its own, before Khazix_E_cas; the client was told
  -- of the units it crossed (LineMissileHitList) and of its end about 0.55 s later. Its end point is not read from the packet: the leap's
  -- point is a choice.
  {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Nothing", PosVar = "TargetPos", EndPosVar = "TargetPos",
    OverrideCastPosition = false, SlotNumber = 5, SlotType = ExtraSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true,
    FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_e_cas.troy", Flags = 0, EffectIDVar = "Trail", EffectIDVarTable = "NextBuffVars", BoneName = "root", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixE", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
    TickRate = 0.03, CanMitigateDuration = false, IsHiddenOnClient = true}},
  {Function = BBMove, Params = {UnitVar = "Owner", TargetVar = "TargetPos", Speed = 0, SpeedVar = "LeapSpeed", Gravity = 0, GravityVar = "LeapGravity", MoveBackBy = 0,
    MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 0,
    IdealDistanceVar = "Distance"}},
}

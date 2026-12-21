-- NOT RETAIL. To the Skies!, 1.0.0.150 (Jayce released in 1.0.0.140). The globals are the 150 file's. Jayce leaps to the target enemy
-- (a move to where the target stands at the cast, stopping 50 short) and, as he lands, every enemy within
-- JayceToTheSkies' secondary cast radius takes Effect1 (+ Coefficient x bonus attack damage) physical damage and is slowed by Effect3
-- percent for Effect5 seconds (150 tooltip; JayceSlow). The landing is the BuffOnMoveEnd of the buff JayceToTheSkiesLock on Jayce.
-- The flight: whatever its length it lasts about 0.385 s, without an arc; the Spell1 clip is played locked at the cast and unlocked at the
-- landing (the RiotZed public source's notes of 4.14-4.16 traffic, kit.jayce.q-leap-traffic and kit.jayce.q-animation-traffic-416).
-- jayce_jump_reticle.troy, which the 150 file preloads, is drawn at the target's point at the cast, on no unit, as Riot's 1.0.0.151 server
-- sent it (replays of 151 games; Jayce has no change in 151). That server also sent, bound to Jayce, an effect whose name hashes to 0x092E67C9
-- (jayce_jump_cas.troy by the RiotZed source); the 150 files have no such particle, so it is not sent here.
TargetExecuteBuildingBlocks = {
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", DestVarTable = "NextBuffVars", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION,
    SlotType = SpellSlots, OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JayceToTheSkiesLock", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
  {Function = BBPlayAnimation, Params = {AnimationName = "Spell1", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = true}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "Target", EffectName = "jayce_jump_reticle.troy", Flags = 0, EffectIDVar = "Reticle", EffectIDVarTable = "CharVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBGetUnitPosition, Params = {UnitVar = "Owner", PositionVar = "From"}},
  {Function = BBGetUnitPosition, Params = {UnitVar = "Target", PositionVar = "To"}},
  {Function = BBDistanceBetweenPoints, Params = {DestVar = "Leap", Point1Var = "From", Point2Var = "To"}},
  {Function = BBMath, Params = {Src1Var = "Leap", Src1Value = 0, Src2Value = 50, DestVar = "Leap", MathOp = MO_SUBTRACT}},
  {Function = BBMath, Params = {Src1Var = "Leap", Src1Value = 0, Src2Value = 10, DestVar = "Leap", MathOp = MO_MAX}},
  {Function = BBMath, Params = {Src1Var = "Leap", Src1Value = 0, Src2Value = 0.385, DestVar = "LeapSpeed", MathOp = MO_DIVIDE}},
  {Function = BBFaceDirection, Params = {TargetVar = "Owner", LocationVar = "To"}},
  {Function = BBMove, Params = {UnitVar = "Owner", TargetVar = "To", Speed = 0, SpeedVar = "LeapSpeed", Gravity = 0, MoveBackBy = 50,
    MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 0,
    IdealDistanceVar = "Leap"}},
}

-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Devastating Charge in progress (see HecarimRamp). While it lasts his attack is HecarimRampAttack (ExtraSpell2 of the 150 character record,
-- the clip Spell3): he turns to the target and charges through the point where it stands, about 800 units a second, ending about 130 past it.
-- The hit itself (damage, stun, knockback, this buff's removal) is HecarimRampAttack's, so a swing that started before the 4 s ran out still
-- lands as the charge's hit.
-- Riot's 1.0.0.151 traffic (150/replays/151, 197 casts, 20/12/2026 review):
-- - speed: +30 % at the first update (at once), then +5 % at each pass of the holder (about 0.26 s), 75 % from the tenth pass (about 2.35 s)
--   (hero replication mMoveSpeed, softcap included: 432.4, 445.9 ... 524.0 on a base of 336). Range +150 at once.
-- - Hecarim_E_speed_buf: made about 1.34 s after the cast and once more about 1.0 s later (the one before it killed in the same frame);
--   85 of 101 casts that ran their whole length have two, which are the sixth pass (55 %) and the tenth (75 %).
-- - the attack is HecarimRampAttack whatever the target: on a turret too he charges and the E is spent (no stun, no knockback).
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Previous", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Passes", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Shown", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "HecarimRampTravelled", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "HecarimRampPrevious", SrcVar = "Previous", SrcVarTable = "InstanceVars" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Run", OwnerVar = "Owner" } },
  { Function = BBRemoveOverrideAutoAttack, Params = { OwnerVar = "Owner", CancelAttack = false } },
  { Function = BBIf, Params = { Src1Var = "SpeedShown", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SpeedParticle", EffectIDVarTable = "InstanceVars" } },
  } },
}
BuffOnPreAttackBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "Level" } },
  { Function = BBOverrideAutoAttack, Params = { OwnerVar = "Owner", SlotType = ExtraSlots, SpellSlot = 1, CancelAttack = false, AutoAttackSpellLevel = 1, AutoAttackSpellLevelVar = "Level" } },
  { Function = BBIf, Params = { Src1Var = "Charging", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Charging", SrcValue = true } },
    { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "Target" } },
    { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "From" } },
    { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "At" } },
    { Function = BBDistanceBetweenPoints, Params = { Point1Var = "From", Point2Var = "At", DestVar = "Gap" } },
    { Function = BBMath, Params = { Src1Var = "Gap", Src1Value = 0, Src2Value = 130, MathOp = MO_ADD, DestVar = "Gap" } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Gap", OffsetAngle = 0, PositionVar = "Through" } },
    { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "Through", Speed = 800, Gravity = 0, IdealDistance = 0, MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = POSTPONE_CURRENT_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION } },
  } },
}
-- One step per stats update (0.25 s, the grid the shipped scripts count on: OrianaSlow's TicksLeft), as Riot's steps come.
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBMath, Params = { Src1Var = "Passes", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVarTable = "InstanceVars", DestVar = "Passes" } },
  { Function = BBMath, Params = { Src1Var = "Passes", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 10, MathOp = MO_MIN, DestVar = "Steps" } },
  { Function = BBMath, Params = { Src1Var = "Steps", Src1Value = 0, Src2Value = 0.05, MathOp = MO_MULTIPLY, DestVar = "Speed" } },
  { Function = BBMath, Params = { Src1Var = "Speed", Src1Value = 0, Src2Value = 0.25, MathOp = MO_ADD, DestVar = "Speed" } },
  { Function = BBIncStat, Params = { Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Speed" } },
  { Function = BBIncStat, Params = { Stat = IncFlatAttackRangeMod, TargetVar = "Owner", Delta = 150 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  -- The effect at the sixth step (55 %) and at the tenth (75 %).
  { Function = BBSetVarInTable, Params = { DestVar = "Show", SrcValue = false } },
  { Function = BBIf, Params = { Src1Var = "Shown", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Passes", Src1VarTable = "InstanceVars", Value2 = 6, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Show", SrcValue = true } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Shown", Src1VarTable = "InstanceVars", Value2 = 2, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Passes", Src1VarTable = "InstanceVars", Value2 = 10, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Show", SrcValue = true } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Show", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "SpeedShown", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SpeedParticle", EffectIDVarTable = "InstanceVars" } },
    } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "SpeedShown", SrcValue = true } },
    { Function = BBMath, Params = { Src1Var = "Shown", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVarTable = "InstanceVars", DestVar = "Shown" } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Hecarim_E_speed_buf.troy", BindObjectVar = "Owner", BoneName = "C_BUFFBONE_GLB_CENTER_LOC", TargetBoneName = "C_BUFFBONE_GLB_CENTER_LOC", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "SpeedParticle", EffectIDVarTable = "InstanceVars" } },
  } },
  -- The distance run so far, which the charge's hit reads (HecarimRampAttack): kept on the hero, since the hit may land after this buff.
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Here" } },
  { Function = BBDistanceBetweenPoints, Params = { Point1Var = "Here", Point2VarTable = "CharVars", Point2Var = "HecarimRampPrevious", DestVar = "Step" } },
  { Function = BBMath, Params = { Src1Var = "HecarimRampTravelled", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "Step", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "HecarimRampTravelled" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "HecarimRampPrevious", SrcVar = "Here" } },
}

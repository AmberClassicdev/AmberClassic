-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Devastating Charge in progress (see HecarimRamp). While it lasts his attack is HecarimRampAttack (ExtraSpell2 of the 150 character record,
-- the clip Spell3): he turns to the target and charges through the point where it stands, and the hit lands during the charge (RiotZed's
-- 4.17 traffic notes, kit.hecarim.e-charge-traffic: about 800 units a second, ending about 130 past the target; the 150 stub of
-- HecarimRampAttack preloads this buff, HecarimRampStunCheck and hecarim_e_tar.troy). Hecarim_E_speed_buf.troy, which the 150 stub of
-- HecarimRamp preloads, shows once the charge has built up (1.3 s, the median of the same notes).
-- Riot's 1.0.0.151 traffic (150/replays/151, 156 casts): the first create comes 1.34 s after the cast (median; 1.13 to 1.57), and the effect
-- is made again about every second while the charge lasts (gap 1.04 s median; 117 casts with two creates, 33 with one, 6 with more), the
-- one before it killed in the same frame. So the effect is made again each second after the first.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Previous", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Travelled", SrcValue = 0 } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Start", SrcVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "NextShow", SrcValue = 1.3 } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBRemoveOverrideAutoAttack, Params = { OwnerVar = "Owner", CancelAttack = false } },
  { Function = BBIf, Params = { Src1Var = "SpeedShown", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SpeedParticle", EffectIDVarTable = "InstanceVars" } },
  } },
}
BuffOnPreAttackBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Charges", SrcValue = false } },
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_AI }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Charges", SrcValue = true } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Charges", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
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
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBRemoveOverrideAutoAttack, Params = { OwnerVar = "Owner", CancelAttack = false } },
  } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Start", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Elapsed" } },
  { Function = BBMath, Params = { Src1Var = "Elapsed", Src1Value = 0, Src2Value = 0.16666666666666666, MathOp = MO_MULTIPLY, DestVar = "Speed" } },
  { Function = BBMath, Params = { Src1Var = "Speed", Src1Value = 0, Src2Value = 0.25, MathOp = MO_ADD, DestVar = "Speed" } },
  { Function = BBMath, Params = { Src1Var = "Speed", Src1Value = 0, Src2Value = 0.75, MathOp = MO_MIN, DestVar = "Speed" } },
  { Function = BBIncStat, Params = { Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Speed" } },
  { Function = BBIncStat, Params = { Stat = IncFlatAttackRangeMod, TargetVar = "Owner", Delta = 150 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "NextShow", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Start", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Elapsed" } },
    { Function = BBIf, Params = { Src1Var = "Elapsed", Src2Var = "NextShow", Src2VarTable = "InstanceVars", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "SpeedShown", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SpeedParticle", EffectIDVarTable = "InstanceVars" } },
      } },
      { Function = BBMath, Params = { Src1Var = "NextShow", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVarTable = "InstanceVars", DestVar = "NextShow" } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "SpeedShown", SrcValue = true } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "Hecarim_E_speed_buf.troy", BindObjectVar = "Owner", BoneName = "C_BUFFBONE_GLB_CENTER_LOC", TargetBoneName = "C_BUFFBONE_GLB_CENTER_LOC", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "SpeedParticle", EffectIDVarTable = "InstanceVars" } },
    } },
  } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Here" } },
  { Function = BBDistanceBetweenPoints, Params = { Point1Var = "Here", Point2VarTable = "InstanceVars", Point2Var = "Previous", DestVar = "Step" } },
  { Function = BBMath, Params = { Src1Var = "Travelled", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Var = "Step", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "InstanceVars", DestVar = "Travelled" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Previous", SrcVar = "Here" } },
}
BuffOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_AI }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
        { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Here" } },
        { Function = BBDistanceBetweenPoints, Params = { Point1Var = "Here", Point2VarTable = "InstanceVars", Point2Var = "Previous", DestVar = "Step" } },
        { Function = BBMath, Params = { Src1Var = "Travelled", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Var = "Step", Src2Value = 0, MathOp = MO_ADD, DestVar = "Fraction" } },
        { Function = BBMath, Params = { Src1Var = "Fraction", Src1Value = 0, Src2Value = 1000, MathOp = MO_DIVIDE, DestVar = "Fraction" } },
        { Function = BBMath, Params = { Src1Var = "Fraction", Src1Value = 0, Src2Value = 1, MathOp = MO_MIN, DestVar = "Fraction" } },
        { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "Level" } },
        { Function = BBGetSpellEffect, Params = { DestVar = "Low", Effect = 4, SpellName = "HecarimRamp", LevelVar = "Level" } },
        { Function = BBGetSpellEffect, Params = { DestVar = "High", Effect = 3, SpellName = "HecarimRamp", LevelVar = "Level" } },
        { Function = BBMath, Params = { Src1Var = "High", Src1Value = 0, Src2Var = "Low", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Span" } },
        { Function = BBMath, Params = { Src1Var = "Span", Src1Value = 0, Src2Var = "Fraction", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Span" } },
        { Function = BBMath, Params = { Src1Var = "Low", Src1Value = 0, Src2Var = "Span", Src2Value = 0, MathOp = MO_ADD, DestVar = "Bonus" } },
        { Function = BBSetVarInTable, Params = { DestVar = "Ratio", SrcValue = 1 } },
        { Function = BBMath, Params = { Src1Var = "Fraction", Src1Value = 0, Src2Value = 0.5, MathOp = MO_MULTIPLY, DestVar = "RatioShare" } },
        { Function = BBMath, Params = { Src1Var = "RatioShare", Src1Value = 0, Src2Value = 0.5, MathOp = MO_ADD, DestVar = "RatioShare" } },
        { Function = BBMath, Params = { Src1Var = "Ratio", Src1Value = 0, Src2Var = "RatioShare", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Ratio" } },
        { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
        { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "RatioDamage" } },
        { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Var = "RatioDamage", Src2Value = 0, MathOp = MO_ADD, DestVar = "Bonus" } },
        { Function = BBSetVarInTable, Params = { DestVar = "DamageAmount", SrcVar = "Bonus" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "Hecarim_E_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
        -- Riot's 1.0.0.151 traffic (122 hits): HecarimRampStunCheck sent as a hidden Stun of 0.01 s, a Stun of 0.01 s beside it (0.3 s on
        -- 11 hits, all on targets with tenacity: a 0.3 s floor of Riot's engine that ours does not have), and the target pushed 258 to 262
        -- units straight away from Hecarim in 0.31 s (827 to 835 a second).
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "HecarimRampStunCheck", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Stun, Duration = 0.01, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
        { Function = BBApplyStun, Params = { AttackerVar = "Owner", TargetVar = "Target", Duration = 0.01 } },
        { Function = BBDistanceBetweenObjects, Params = { ObjectVar1 = "Owner", ObjectVar2 = "Target", DestVar = "Gap" } },
        { Function = BBMath, Params = { Src1Var = "Gap", Src1Value = 0, Src2Value = 260, MathOp = MO_ADD, DestVar = "Gap" } },
        { Function = BBMoveAway, Params = { UnitVar = "Target", AwayFromVar = "Owner", Distance = 0, DistanceVar = "Gap", Speed = 840, Gravity = 0, IdealDistance = 0, DistanceInner = 0, MovementType = FIRST_WALL_HIT, MovementOrdersType = POSTPONE_CURRENT_ORDER, MovementOrdersFacing = KEEP_CURRENT_FACING } },
        { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
      } },
    } },
  } },
}

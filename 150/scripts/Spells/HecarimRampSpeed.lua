-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Devastating Charge in progress (see HecarimRamp).
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Previous", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Travelled", SrcValue = 0 } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Start", SrcVar = "Now" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Start", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Elapsed" } },
  { Function = BBMath, Params = { Src1Var = "Elapsed", Src1Value = 0, Src2Value = 0.2, MathOp = MO_MULTIPLY, DestVar = "Speed" } },
  { Function = BBMath, Params = { Src1Var = "Speed", Src1Value = 0, Src2Value = 0.25, MathOp = MO_ADD, DestVar = "Speed" } },
  { Function = BBMath, Params = { Src1Var = "Speed", Src1Value = 0, Src2Value = 0.75, MathOp = MO_MIN, DestVar = "Speed" } },
  { Function = BBIncStat, Params = { Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Speed" } },
  { Function = BBIncStat, Params = { Stat = IncFlatAttackRangeMod, TargetVar = "Owner", Delta = 150 } },
}
BuffOnUpdateActionsBuildingBlocks = {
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
        { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 1, SpellName = "HecarimRamp" } },
        { Function = BBMath, Params = { Src1Var = "Fraction", Src1Value = 0, Src2Value = 0.5, MathOp = MO_MULTIPLY, DestVar = "RatioShare" } },
        { Function = BBMath, Params = { Src1Var = "RatioShare", Src1Value = 0, Src2Value = 0.5, MathOp = MO_ADD, DestVar = "RatioShare" } },
        { Function = BBMath, Params = { Src1Var = "Ratio", Src1Value = 0, Src2Var = "RatioShare", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Ratio" } },
        { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
        { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "RatioDamage" } },
        { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Var = "RatioDamage", Src2Value = 0, MathOp = MO_ADD, DestVar = "Bonus" } },
        { Function = BBMath, Params = { Src1Var = "DamageAmount", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVar = "DamageAmount" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "Hecarim_E_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
        { Function = BBApplyStun, Params = { AttackerVar = "Owner", TargetVar = "Target", Duration = 0.3 } },
        { Function = BBDistanceBetweenObjects, Params = { ObjectVar1 = "Owner", ObjectVar2 = "Target", DestVar = "Gap" } },
        { Function = BBMath, Params = { Src1Var = "Gap", Src1Value = 0, Src2Value = 300, MathOp = MO_ADD, DestVar = "Gap" } },
        { Function = BBMoveAway, Params = { UnitVar = "Target", AwayFromVar = "Owner", Distance = 0, DistanceVar = "Gap", Speed = 840, Gravity = 0, IdealDistance = 0, DistanceInner = 0, MovementType = FIRST_WALL_HIT, MovementOrdersType = POSTPONE_CURRENT_ORDER, MovementOrdersFacing = KEEP_CURRENT_FACING } },
        { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
      } },
    } },
  } },
}

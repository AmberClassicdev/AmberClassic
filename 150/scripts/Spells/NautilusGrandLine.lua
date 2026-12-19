-- Nautilus, Depth Charge (R), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- A shockwave runs through the ground to the target at MissileSpeed (1400). Enemies it passes are knocked up for 0.5 s and take Effect1 +
-- Coefficient * AP magic damage; at the target it erupts for Effect2 + Coefficient2 * AP, knocking the target up and stunning it for Effect5
-- seconds in all (release text; Coefficient2 and the effects of the 150 data).
-- Reconstruction: the wave's path is the line from Nautilus to the target when he casts, 125 units either side (a unit counts when
-- |offset angle| x distance <= 7162, i.e. about 125 units off the line), and each unit on it is hit when the wave would reach it there.
TargetExecuteBuildingBlocks = {
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBDistanceBetweenObjects, Params = { DestVar = "Reach", ObjectVar1 = "Owner", ObjectVar2 = "Target" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Speed", DataField = "MissileSpeed" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Reach",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBGetOffsetAngle, Params = { UnitVar = "Owner", OffsetPointVar = "Unit", OutputAngleVar = "Angle" } },
    { Function = BBDistanceBetweenObjects, Params = { DestVar = "Away", ObjectVar1 = "Owner", ObjectVar2 = "Unit" } },
    { Function = BBMath, Params = { Src1Var = "Angle", Src2Var = "Away", Src1Value = 0, Src2Value = 0, DestVar = "Off", MathOp = MO_MULTIPLY } },
    { Function = BBIf, Params = { Src1Var = "Off", Value2 = 7162, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Off", Value2 = -7162, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBMath, Params = { Src1Var = "Away", Src2Var = "Speed", Src1Value = 0, Src2Value = 0, DestVar = "Delay", MathOp = MO_DIVIDE } },
        { Function = BBIf, Params = { Src1Var = "Unit", Src2Var = "Target", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "NautilusGrandLineTracker",
              BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
              Duration = 0, DurationVar = "Delay", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false,
              IsHiddenOnClient = true } },
        } },
      } },
    } },
  } },
  { Function = BBMath, Params = { Src1Var = "Reach", Src2Var = "Speed", Src1Value = 0, Src2Value = 0, DestVar = "Delay", MathOp = MO_DIVIDE } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "WaveSpeed", SrcVar = "Speed" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "WaveReach", SrcVar = "Reach" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "NautilusGrandLineStart", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 0, DurationVar = "Delay", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "NautilusGrandLineTarget",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
      DurationVar = "Delay", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}

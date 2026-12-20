-- Syndra, Unleashed Power: the volley, on Syndra (see SyndraR.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The first shot at 0.25 s, then one every 0.13 s: her own three, then the nearest Dark Sphere within SyndraR's CastRadius each time, which is spent. Ends after
-- seven shots, when no sphere is left, or when the target or Syndra dies.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Victim", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "RLevel", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Fired", RequiredVarTable = "InstanceVars" } },
  -- The first shot leaves 0.25 s after the cast, when the three spheres have flown out (Riot 1.0.0.150/1501 traffic), then one every 0.13 s.
  { Function = BBGetTime, Params = { DestVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Value = 0.12, DestVar = "LastShot", DestVarTable = "InstanceVars", MathOp = MO_ADD } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.13, TrackTimeVar = "LastShot", TrackTimeVarTable = "InstanceVars",
      ExecuteImmediately = false }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Victim", SrcVar = "Victim", SrcVarTable = "InstanceVars" } },
    { Function = BBSetVarInTable, Params = { DestVar = "RLevel", SrcVar = "RLevel", SrcVarTable = "InstanceVars" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Ready", SrcValue = 0 } },
    { Function = BBIf, Params = { Src1Var = "Victim", CompareOp = CO_IS_DEAD }, SubBlocks = {
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_DEAD }, SubBlocks = {
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Fired", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 200, OffsetAngle = 240, PositionVar = "From" } },
        { Function = BBSetVarInTable, Params = { DestVar = "Ready", SrcValue = 1 } },
      } },
      { Function = BBIf, Params = { Src1Var = "Fired", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 200, OffsetAngle = 180, PositionVar = "From" } },
        { Function = BBSetVarInTable, Params = { DestVar = "Ready", SrcValue = 1 } },
      } },
      { Function = BBIf, Params = { Src1Var = "Fired", Src1VarTable = "InstanceVars", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 200, OffsetAngle = 120, PositionVar = "From" } },
        { Function = BBSetVarInTable, Params = { DestVar = "Ready", SrcValue = 1 } },
      } },
      { Function = BBIf, Params = { Src1Var = "Fired", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBGetSpellEffect, Params = { DestVar = "Gather", SpellName = "SyndraR", DataField = "CastRadius" } },
        { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Gather",
            Flags = "AffectFriends AffectMinions AffectUntargetable ", IteratorVar = "Sphere", MaximumUnitsToPick = 1,
            BuffNameFilter = "SyndraQSpell", InclusiveBuffFilter = true }, SubBlocks = {
          { Function = BBGetUnitPosition, Params = { UnitVar = "Sphere", PositionVar = "From" } },
          { Function = BBSpellBuffRemove, Params = { TargetVar = "Sphere", AttackerVar = "Owner", BuffName = "SyndraQSpell" } },
          { Function = BBSetVarInTable, Params = { DestVar = "Ready", SrcValue = 1 } },
        } },
      } },
      { Function = BBIf, Params = { Src1Var = "Ready", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Victim", PosVar = "Victim", EndPosVar = "Victim",
            OverrideCastPosition = true, OverrideCastPosVar = "From", SlotNumber = 3, SlotType = ExtraSlots, OverrideForceLevel = 0,
            OverrideForceLevelVar = "RLevel", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false,
            ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
        { Function = BBMath, Params = { Src1Var = "Fired", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, DestVar = "Fired",
            DestVarTable = "InstanceVars", MathOp = MO_ADD } },
        { Function = BBIf, Params = { Src1Var = "Fired", Src1VarTable = "InstanceVars", Value2 = 7, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
          { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
        } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
      } },
    } },
  } },
}

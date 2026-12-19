-- Lulu, Pix, Faerie Companion: the three bolts, 0.1 s apart, from Pix at the unit this buff is on (Attacker is Lulu). NOT RETAIL: written
-- for Amberline. Reconstruction (RiotZed 4.17, MIT): the spacing of the bolts.
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Fired", DestVarTable = "InstanceVars", SrcValue = 0 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.1, TrackTimeVar = "LastBolt", TrackTimeVarTable = "InstanceVars",
      ExecuteImmediately = true }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Fired", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_LESS_THAN }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Pix", SrcVar = "Pix", SrcVarTable = "CharVars" } },
      { Function = BBGetUnitPosition, Params = { UnitVar = "Pix", PositionVar = "PixPos" } },
      { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "TargetPos" } },
      { Function = BBSpellCast, Params = { CasterVar = "Attacker", TargetVar = "Owner", PosVar = "TargetPos", EndPosVar = "TargetPos",
          OverrideCastPosition = true, OverrideCastPosVar = "PixPos", SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 1,
          OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
          UpdateAutoAttackTimer = false } },
      { Function = BBMath, Params = { Src1Var = "Fired", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, DestVar = "Fired",
          DestVarTable = "InstanceVars", MathOp = MO_ADD } },
    } },
  } },
}

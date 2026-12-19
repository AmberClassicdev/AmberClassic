-- Lulu, Pix, Faerie Companion: Pix's three bolts at the unit this buff is on (Attacker is Lulu). NOT RETAIL: written for Amberline.
-- LuluFaerieMultishot is the buff the 150 files of LuluPassive and LuluFaerieAttackAid preload. As the attack is released Lulu fires
-- LuluPassiveMissileController (ExtraSpell4 of the 150 character file) toward the target, then Pix's bolts leave 0.13 s later, 0.1 s
-- apart (the order and the times are RiotZed's 4.17 notes, kit.lulu.traffic-417).
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Fired", DestVarTable = "InstanceVars", SrcValue = 0 } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Value = 0.13, DestVar = "First", DestVarTable = "InstanceVars", MathOp = MO_ADD } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "TargetPos" } },
  { Function = BBSpellCast, Params = { CasterVar = "Attacker", TargetVar = "Nothing", PosVar = "TargetPos", EndPosVar = "TargetPos",
      OverrideCastPosition = false, SlotNumber = 3, SlotType = ExtraSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true,
      FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBIf, Params = { Src1Var = "Now", Src2Var = "First", Src2VarTable = "InstanceVars", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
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
  } },
}

-- Lulu, Pix, Faerie Companion: Pix's three bolts at the unit this buff is on (Attacker is Lulu). NOT RETAIL: written for Amberline.
-- LuluFaerieMultishot is the buff the 150 files of LuluPassive and LuluFaerieAttackAid preload. As the attack is released Lulu fires
-- LuluPassiveMissileController (ExtraSpell4 of the 150 character file) toward the target, then Pix's bolts leave 0.13 s later, 0.1 s
-- apart (the order and the times are RiotZed's 4.17 notes, kit.lulu.traffic-417).
-- Pix casts each bolt itself (ExtraSpell1 of the 150 LuluFaerie file is LuluPassiveMissile) and turns to the target first: Riot's
-- 1.0.0.150/151 replays name Pix as the caster of every LuluPassiveMissile (0x3A) and send a FaceDirection (0x4D) on Pix in the same frame.
-- Both casts carry the force-casting bit (0x04 of the cast flags) in those replays.
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Fired", DestVarTable = "InstanceVars", SrcValue = 0 } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Value = 0.13, DestVar = "First", DestVarTable = "InstanceVars", MathOp = MO_ADD } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "TargetPos" } },
  { Function = BBSpellCast, Params = { CasterVar = "Attacker", TargetVar = "Nothing", PosVar = "TargetPos", EndPosVar = "TargetPos",
      OverrideCastPosition = false, SlotNumber = 3, SlotType = ExtraSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true,
      FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = true, UpdateAutoAttackTimer = false } },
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
        { Function = BBFaceDirection, Params = { TargetVar = "Pix", LocationVar = "TargetPos" } },
        { Function = BBSpellCast, Params = { CasterVar = "Pix", TargetVar = "Owner", PosVar = "TargetPos", EndPosVar = "TargetPos",
            OverrideCastPosition = false, SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 1,
            OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = true,
            UpdateAutoAttackTimer = false } },
        { Function = BBMath, Params = { Src1Var = "Fired", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, DestVar = "Fired",
            DestVarTable = "InstanceVars", MathOp = MO_ADD } },
      } },
    } },
  } },
}

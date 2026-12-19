-- Varus, Piercing Arrow (Q), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- A charged shot: holding the key readies it, letting go fires (the 1.0.0.150 client; its tooltip calls the release the second cast).
-- The cast starts the charge (the VarusQ buff, named after the release's stub: one file is the spell and its buff) and Varus moves
-- 20 % slower while he holds it. The client sends charge updates with its aim and, when the key is let go, a release flag (the server's
-- ChargePackets: CharVars ChargePosition and ChargeReleased; CharVars.Charging tells the server a charge runs). At the release the arrow
-- (VarusQMissile, extra slot 0) flies toward the aim. Charge = time held / the data's ChannelDuration, at most 1. The range grows from
-- the data's CastRange by 700 units at full charge; the damage goes from Effect1 to Effect2, and the total attack damage ratio from
-- Coefficient (100 %) to 160 %. Each enemy after the first takes Effect3 % less, down to 33 % (VarusQMissile). Held Effect5 seconds
-- without a release, the shot fails and Effect4 % of the mana cost comes back.
-- Sources: the 1.0.0.150 tooltip (20 % slow, 4 s, half the mana back, minimum 33 %); a guide of September 2012 quoting the tooltip
-- (+1.0 to +1.6 per attack damage; the wiki's patch history has 165 % later). Reconstruction: the 1625 range at full charge (release
-- guides), the linear growth.

SelfExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBSetVarInTable, Params = { DestVar = "ChargeReleased", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Charging", DestVarTable = "CharVars", SrcValue = 1 } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBSetVarInTable, Params = { DestVar = "ChargePosition", DestVarTable = "CharVars", SrcVar = "TargetPos" } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Start" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Start", DestVarTable = "NextBuffVars", SrcVar = "Start" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Hold", Effect = 5, LevelVar = "Level" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "VarusQ", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Hold", BuffVarsTable = "NextBuffVars", TickRate = 0.05,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Start", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Level", RequiredVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", Delta = -0.2 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "ChargeReleased", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Released", SrcVar = "ChargeReleased", SrcVarTable = "CharVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "ChargeReleased", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Charging", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", SrcVar = "Level", SrcVarTable = "InstanceVars" } },
  { Function = BBIf, Params = { Src1Var = "Released", Value2 = 1, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBGetSpellEffect, Params = { DestVar = "Cost", SpellName = "VarusQ", DataField = "ManaCost", DataFieldByLevel = true, LevelVar = "Level" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Refund", SpellName = "VarusQ", Effect = 4, LevelVar = "Level" } },
      { Function = BBMath, Params = { Src1Var = "Cost", Src1Value = 0, Src2Var = "Refund", Src2Value = 0, DestVar = "Refund", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "Refund", Src1Value = 0, Src2Value = 0.01, DestVar = "Refund", MathOp = MO_MULTIPLY } },
      { Function = BBIncPAR, Params = { TargetVar = "Owner", Delta = 0, DeltaVar = "Refund", PARType = PAR_MANA } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Released", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Start", Src2VarTable = "InstanceVars", Src2Value = 0, DestVar = "Held",
        MathOp = MO_SUBTRACT } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Full", SpellName = "VarusQ", DataField = "ChannelDuration" } },
    { Function = BBMath, Params = { Src1Var = "Held", Src1Value = 0, Src2Var = "Full", Src2Value = 0, DestVar = "Charge", MathOp = MO_DIVIDE } },
    { Function = BBMath, Params = { Src1Var = "Charge", Src1Value = 0, Src2Value = 1, DestVar = "Charge", MathOp = MO_MIN } },
    { Function = BBMath, Params = { Src1Var = "Charge", Src1Value = 0, Src2Value = 0, DestVar = "Charge", MathOp = MO_MAX } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Range", SpellName = "VarusQ", DataField = "CastRange" } },
    { Function = BBMath, Params = { Src1Var = "Charge", Src1Value = 0, Src2Value = 700, DestVar = "Extra", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "Range", Src1Value = 0, Src2Var = "Extra", Src2Value = 0, DestVar = "Range", MathOp = MO_ADD } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Low", SpellName = "VarusQ", Effect = 1, LevelVar = "Level" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "High", SpellName = "VarusQ", Effect = 2, LevelVar = "Level" } },
    { Function = BBMath, Params = { Src1Var = "High", Src1Value = 0, Src2Var = "Low", Src2Value = 0, DestVar = "Gap", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "Gap", Src1Value = 0, Src2Var = "Charge", Src2Value = 0, DestVar = "Gap", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "Low", Src1Value = 0, Src2Var = "Gap", Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD } },
    { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "TotalAD" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "VarusQ", DataField = "Coefficient" } },
    { Function = BBMath, Params = { Src1Var = "Charge", Src1Value = 0, Src2Value = 0.6, DestVar = "Growth", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "Growth", Src1Value = 0, Src2Value = 1, DestVar = "Growth", MathOp = MO_ADD } },
    { Function = BBMath, Params = { Src1Var = "Ratio", Src1Value = 0, Src2Var = "Growth", Src2Value = 0, DestVar = "Ratio", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "TotalAD", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, DestVar = "ADPart", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "ADPart", Src2Value = 0, DestVar = "QDamage", DestVarTable = "CharVars",
        MathOp = MO_ADD } },
    { Function = BBSetVarInTable, Params = { DestVar = "QHits", DestVarTable = "CharVars", SrcValue = 0 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Aim", SrcVar = "ChargePosition", SrcVarTable = "CharVars" } },
    { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "Aim" } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Range", OffsetAngle = 0, PositionVar = "EndPos" } },
    { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "EndPos", EndPosVar = "EndPos",
        OverrideCastPosition = false, SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
        OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
        UpdateAutoAttackTimer = false } },
  } },
}

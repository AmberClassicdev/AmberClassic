-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- The Volatile Spiderling's fuse (hidden, 2.5 s, Elise its caster): it bursts when this ends (see EliseHumanW).
-- While it burns, as measured on the 262 spiderlings of Riot's 1.0.0.150/151 replays (22 December 2026), on every update (a quarter second):
-- * the spiderling runs faster: its record's 460 as it appears, +10% at the first update, then 9% more at each one up to +73% (replicated
--   speeds under the soft caps: 451, 483, 503.7, 524.4 ... 627.9, and 451 again once this is gone);
-- * it is sent again, on foot, to the enemy it goes for (one path per 0.26 s, from up to 500 away). That this is the closest one is
--   the RiotZed kit's reading, as in EliseHumanW: the replays do not settle it.
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Updates", SrcValue = -1 } },
}
BuffOnUpdateStatsBuildingBlocks = {
  -- The first run is the add's own.
  { Function = BBMath, Params = { Src1Var = "Updates", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVar = "Updates", DestVarTable = "InstanceVars" } },
  { Function = BBIf, Params = { Src1Var = "Updates", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Updates", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0.09, MathOp = MO_MULTIPLY, DestVar = "Haste" } },
    { Function = BBMath, Params = { Src1Var = "Haste", Src1Value = 0, Src2Value = 0.01, MathOp = MO_ADD, DestVar = "Haste" } },
    { Function = BBMath, Params = { Src1Var = "Haste", Src1Value = 0, Src2Value = 0.73, MathOp = MO_MIN, DestVar = "Haste" } },
    { Function = BBIncStat, Params = { Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Haste" } },
  } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
  { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Elise", CenterVar = "Owner", Range = 500, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", MaximumUnitsToPick = 1 }, SubBlocks = {
    { Function = BBIssueOrder, Params = { WhomToOrderVar = "Owner", TargetOfOrderVar = "Unit", Order = AI_MOVETO } },
  } },
}

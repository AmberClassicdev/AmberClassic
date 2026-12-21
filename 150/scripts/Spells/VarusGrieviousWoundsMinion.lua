-- Varus, Hail of Arrows: the healing cut on a minion or monster (see VarusEMissile.lua). NOT RETAIL: written for Amberline. The 1.0.0.150 stub holds
-- the icon and name of GrievousWound and no torch, so a minion shows no Global_Mortal_Strike.troy, as in Riot's traffic. The cut is the half of the
-- healing received that GrievousWound's 1.0.0.132 script takes; the regeneration half is its BuffOnUpdateStats.
BuffOnHealBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Health", Value2 = 0, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Health", Src1Value = 0, Src2Value = 0.5, DestVar = "EffectiveHeal", MathOp = MO_MULTIPLY } },
    { Function = BBSetReturnValue, Params = { SrcVar = "EffectiveHeal" } },
  } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentHPRegenMod, TargetVar = "Owner", Delta = -0.5 } },
}

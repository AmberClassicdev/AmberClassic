-- NOT RETAIL. ForceofNature (1.0.0.132 script: a heal of 0.35% of maximum Health each second) as Riot's 1.0.0.150 server ran it: the same
-- 0.35% a second is Health Regen. 1.0.0.150 replay ef6436cb: Warwick, 1651.55 maximum Health, buys the item for two Regrowth Pendants and
-- the replicated Health Regen rises by 7.78 a second = 8 - 6 + 0.0035 x 1651.55. Three 1.0.0.151 purchases give the same sum, and a
-- fourth (Dr. Mundo with Spirit Visage) gives it multiplied by Spirit Visage's 1.15.
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Value = {} },
  { Global = "BuffOnUpdateStatsBuildingBlocks", New = true, Value = {
    { Function = BBGetPAROrHealth, Params = { DestVar = "MaxHealth", OwnerVar = "Owner", Function = GetMaxHealth, PARType = PAR_MANA } },
    { Function = BBMath, Params = { Src1Var = "MaxHealth", Src1Value = 0, Src2Value = 0.0035, DestVar = "Regen", MathOp = MO_MULTIPLY } },
    { Function = BBIncStat, Params = { Stat = IncFlatHPRegenMod, TargetVar = "Owner", DeltaVar = "Regen", Delta = 0 } },
  } },
}

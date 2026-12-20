-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Skittering Frenzy on a spiderling: Effect2 (60-140)% attack speed for 3.5 s (Riot's 1.0.0.150 traffic: Haste, 3.5 s, visible, the
-- spiderling its own caster, one tick after Elise's EliseSpiderW). The figure comes with the buff (see EliseSpiderW).
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Haste", RequiredVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Haste", DeltaVarTable = "InstanceVars" } },
}

-- NOT RETAIL. Unseen Threat's slow (1.0.0.150): InstanceVars.MoveSpeedMod (negative, set by KhazixPassive), added to the holder's bonuses. No effect: Riot's 1.0.0.150/151 server drew none with any of the 486 KhazixPSlow of the replays.
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "MoveSpeedMod", RequiredVarTable = "InstanceVars"}},
}
-- The additive stat, added to the holder's own bonuses, not a multiplicative slow: Riot's replays (1.0.0.151, replicated speeds) leave
-- 0.652 to 0.688 of the speed, 100 of 200 slows, where a multiplicative slow leaves the same share on everyone.
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", DeltaVar = "MoveSpeedMod",
    DeltaVarTable = "InstanceVars", Delta = 0}},
}

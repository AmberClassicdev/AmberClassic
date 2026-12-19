-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Human Form: ends Spider Form (the EliseR buff, see there).
SelfExecuteBuildingBlocks = {
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EliseR", ResetDuration = 0 } },
}

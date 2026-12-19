-- NOT RETAIL. Jayce's passive, 1.0.0.150: 40 movement speed and no unit collision for 1.25 s after each transform (150 passive text).
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncFlatMovementSpeedMod, TargetVar = "Owner", Delta = 40}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetGhosted}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = false, Status = SetGhosted}},
}

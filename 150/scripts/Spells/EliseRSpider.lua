-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Human Form: ends Spider Form (the EliseR buff, see there).
-- Not while Rappel (EliseSpiderE) holds her: in Riot's 150/151 replays no spell of hers but the descent is cast during any of 50 Rappels
-- (RiotZed 4.17 blocks them the same way). Without it a Human Form cast in Rappel left the spider E in her human book.
CanCastBuildingBlocks = {
  { Function = BBSetReturnValue, Params = { SrcValue = true } },
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Nothing", BuffName = "EliseSpiderE" }, SubBlocks = {
    { Function = BBSetReturnValue, Params = { SrcValue = false } },
  }},
}
SelfExecuteBuildingBlocks = {
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EliseR", ResetDuration = 0 } },
}

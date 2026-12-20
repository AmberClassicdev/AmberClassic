-- Zyra, Rise of the Thorns: the second between the thorn and the end of her plant form (see ZyraPQueenOfThorns). NOT RETAIL: written for
-- Amberline; the 150 client ships this name with an empty script.
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZyraPQueenOfThorns" } },
}

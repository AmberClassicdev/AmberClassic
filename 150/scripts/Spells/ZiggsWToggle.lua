-- Ziggs, Satchel Charge: the recast that detonates the lying charge (see ZiggsW.lua). NOT RETAIL: written for Amberline.
SelfExecuteBuildingBlocks = {
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZiggsW" } },
}

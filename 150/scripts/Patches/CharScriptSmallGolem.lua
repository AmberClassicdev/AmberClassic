-- NOT RETAIL. The 1.0.0.150 record of this monster (DATA/Characters/SmallGolem/SmallGolem.inibin) already holds the changes its 1.0.0.132 character
-- script makes when it spawns (the BBIncPermanent* blocks of CharOnActivate): each 150 value is the 132 value plus the script's delta.
-- The 150 script ships without code and the 132 one runs, so it would add each delta a second time. This patch sets them to 0.
Patches = {
  { Global = "CharOnActivateBuildingBlocks", Function = "BBIncPermanentStat", Where = { Stat = "IncPermanentFlatHPPoolMod", Delta = -150 }, Set = { Delta = 0 } },
  { Global = "CharOnActivateBuildingBlocks", Function = "BBIncPermanentStat", Where = { Stat = "IncPermanentFlatPhysicalDamageMod", Delta = -3 }, Set = { Delta = 0 } },
  { Global = "CharOnActivateBuildingBlocks", Function = "BBIncPermanentGoldReward", Where = { Delta = -8 }, Set = { Delta = 0 } },
  { Global = "CharOnActivateBuildingBlocks", Function = "BBIncPermanentExpReward", Where = { Delta = -12 }, Set = { Delta = 0 } },
}

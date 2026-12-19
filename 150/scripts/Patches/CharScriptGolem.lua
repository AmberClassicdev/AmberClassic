-- NOT RETAIL. The 1.0.0.150 record of this monster (DATA/Characters/Golem/Golem.inibin) already holds the changes its 1.0.0.132 character
-- script makes when it spawns (the BBIncPermanent* blocks of CharOnActivate): each 150 value is the 132 value plus the script's delta.
-- The 150 script ships without code and the 132 one runs, so it would add each delta a second time. This patch sets them to 0.
-- Health, gold and experience match exactly. The 150 attack damage (59) is 8 above the 132 record (51), not 3: 51 + 3 = 54 is the 132
-- monster, and patch notes V1.0.0.135 (General, Small Golem camp) say "Medium Golem base damage increased to 59 from 54", so the 150 record
-- holds the newer number and that delta is set to 0 as well.
Patches = {
  { Global = "CharOnActivateBuildingBlocks", Function = "BBIncPermanentStat", Where = { Stat = "IncPermanentFlatHPPoolMod", Delta = 150 }, Set = { Delta = 0 } },
  { Global = "CharOnActivateBuildingBlocks", Function = "BBIncPermanentStat", Where = { Stat = "IncPermanentFlatPhysicalDamageMod", Delta = 3 }, Set = { Delta = 0 } },
  { Global = "CharOnActivateBuildingBlocks", Function = "BBIncPermanentGoldReward", Where = { Delta = 8 }, Set = { Delta = 0 } },
  { Global = "CharOnActivateBuildingBlocks", Function = "BBIncPermanentExpReward", Where = { Delta = 24 }, Set = { Delta = 0 } },
}

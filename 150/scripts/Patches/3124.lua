-- NOT RETAIL. Guinsoo's Rageblade (1.0.0.132 item script). Its OnDeactivate takes back 4% Attack Speed and 7 Ability Power that only its
-- OnBuffActivate gives, and buying the item does not run OnBuffActivate: in Riot's replays the purchase gives 45 Ability Power and no Attack
-- Speed (five purchases in 1.0.0.151, whose patch notes do not mention the item; the 1.0.0.150 client text says the same).
-- Reconstruction: with nothing given, nothing is taken back on sale (no replay shows a sale).
Patches = {
  { Global = "OnDeactivateBuildingBlocks", Value = {} },
}

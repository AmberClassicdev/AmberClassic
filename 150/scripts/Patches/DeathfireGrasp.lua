-- NOT RETAIL. DeathfireGrasp, the window buff Deathfire Grasp (3128) keeps on its holder (1.0.0.132 script: 15% cooldown reduction while
-- held). Patch notes V1.0.0.150, Items, Deathfire Grasp: "No longer grants Cooldown Reduction." The 1.0.0.150 client text lists +80 Ability
-- Power and the active only (game_item_tooltip_3128). The buff stays (the item's script keeps it alive); what it gives and takes back is 0.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBIncPermanentStat", Where = { Stat = "IncPermanentPercentCooldownMod" }, Set = { Delta = 0 } },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBIncPermanentStat", Where = { Stat = "IncPermanentPercentCooldownMod" }, Set = { Delta = 0 } },
}

-- NOT RETAIL. Frozen Mallet (1.0.0.132 script: 40% slow, 30% for a ranged holder, for 2 seconds) with the 1.0.0.150 fix. Patch notes
-- V1.0.0.150, Items, Frozen Mallet: "Fixed: Slow duration now correctly lasts for 2.5 seconds instead of 2." The 1.0.0.150 client text says
-- the same (game_item_tooltip_3022: "by 40% for 2.5 seconds (30% for ranged attacks)"). The four adds of the script (the three rows and the
-- ItemSlow marker) last 2.5 seconds.
Patches = {
  { Global = "ItemOnHitUnitBuildingBlocks", Function = "BBSpellBuffAdd", Where = { Duration = 2 }, Set = { Duration = 2.5 }, Count = 4 },
}

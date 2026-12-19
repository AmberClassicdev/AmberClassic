-- NOT RETAIL. LightningRodChain, the chain lightning of Ionic Spark (1.0.0.132 script: 110 magic damage) at its 1.0.0.150 figure. Patch
-- notes V1.0.0.142, Items, Ionic Spark: "Chain lightning damage increased to 125 from 110." The 1.0.0.150 client text says the same
-- (game_item_tooltip_3178: "dealing 125 magic damage to up to 4 targets").
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBApplyDamage", Where = { Damage = 110 }, Set = { Damage = 125 } },
}

-- NOT RETAIL. SunfireCloakParticle, the aura of Sunfire Cape (1.0.0.132 script: 35 magic damage a second) at its 1.0.0.150 figure. Patch
-- notes V1.0.0.139, Items: "Sunfire Cape: aura damage increased to 40 from 35." The 1.0.0.150 client text says the same
-- (game_item_tooltip_3068: "Deals 40 magic damage per second to nearby enemies").
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBApplyDamage", Where = { Damage = 35 }, Set = { Damage = 40 } },
}

-- NOT RETAIL. Zeke's Herald, item 3050 (1.0.0.132 script: Stark's Fervor, whose aura gives allies 20% attack speed, 20% life steal and 30
-- health regeneration per 5 seconds and takes 20 armor off nearby enemies) at its 1.0.0.150 figures. Patch notes V1.0.0.133, Items:
-- "Stark's Fervor remade and renamed to Zeke's Herald ... Unique aura changed to: Nearby allied champions gain +20% attack speed and +12%
-- life steal from: +20% attack speed and +20% life steal, +30 health regeneration, and Unique aura: Nearby enemy champions suffer -20
-- armor." The 1.0.0.150 client text says the same (game_item_tooltip_3050: "Grants nearby allied champions 12% Life Steal and 20% Attack
-- Speed"). The life steal is 0.12, the regeneration the ally buffs read is 0 and the enemy aura's sweep is taken out.
Patches = {
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "LifeStealMod" }, Set = { SrcValue = 0.12 } },
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "HealthRegenMod" }, Set = { SrcValue = 0 } },
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Function = "BBForEachUnitInTargetArea", Where = { BuffNameFilter = "RallyingBanner" }, Blocks = {} },
}

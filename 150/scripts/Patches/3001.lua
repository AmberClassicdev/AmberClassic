-- NOT RETAIL. Abyssal Scepter (1.0.0.132 script: the aura takes 20 magic resist off enemies within 1000) with the 1.0.0.146 change. Patch
-- notes V1.0.0.146, Items, Abyssal Scepter: "Aura range reduced to 600 from 1000."
Patches = {
  { Global = "UpdateSelfBuffStatsBuildingBlocks", Function = "BBForEachUnitInTargetArea", Where = { BuffNameFilter = "AbyssalScepterAura" }, Set = { Range = 600 } },
}

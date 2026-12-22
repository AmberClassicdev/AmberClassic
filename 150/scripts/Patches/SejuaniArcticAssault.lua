-- NOT RETAIL. SejuaniArcticAssault (1.0.0.132 script, which still runs on 1.0.0.150): the charge has no target unit, and Riot sent these two effects
-- with target 0 (48 of 48 each in the replays); here Target read as Sejuani.
Patches = {
  { Global = "BuffOnMoveEndBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "sejuani_arctic_assault_cas_03.troy" }, Set = { TargetObjectVar = "Nothing" } },
  { Global = "BuffOnMoveEndBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Sejuani_ArcticAssault_Impact.troy" }, Set = { TargetObjectVar = "Nothing" } },
}

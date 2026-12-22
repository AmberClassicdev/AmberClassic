-- NOT RETAIL. ShyvanaTransformLeap (1.0.0.132 script, which still runs on 1.0.0.150): the leap has no target unit, and Riot sent this effect with
-- target 0 (53 of 53 in the replays); here Target read as Shyvana.
Patches = {
  { Global = "BuffOnMoveSuccessBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "shyvana_ult_impact_01.troy" }, Set = { TargetObjectVar = "Nothing" } },
}

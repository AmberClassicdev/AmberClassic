-- NOT RETAIL. ViktorChaosStormGuide (1.0.0.132 script: the marker under the storm's target) names its second ring
-- "Viktor_ChaosStorm_indicator_02.troy"; Riot's server sent that name (1.0.0.145 game, 7 rings of 7), but the client's file is
-- Viktor_ChaosStorm_indicator02.troybin, so the ring never showed. It is shown here, like the other effects lost to a spelling mistake
-- (project owner's choice).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Viktor_ChaosStorm_indicator_02.troy" }, Set = { EffectName = "Viktor_ChaosStorm_indicator02.troy" } },
}

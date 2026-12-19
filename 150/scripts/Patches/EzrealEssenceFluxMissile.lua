-- NOT RETAIL. EzrealEssenceFluxMissile, Essence Flux's wave (1.0.0.132 script) with the 1.0.0.150 change "Essence Flux no longer reduces enemy
-- attack speed" (patch notes 1.0.0.150, riftpatchnotes.com; the 150 tooltip names only the damage and the allies' attack speed). The enemy
-- debuff the 132 script adds is left out. The damage (70-250, ratio 0.8, notes 1.0.0.146) is a BbScriptOverridesLine row.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "EzrealEssenceFluxMissile" }, Blocks = {} },
}

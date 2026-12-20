-- NOT RETAIL. EzrealEssenceFluxMissile, Essence Flux's wave (1.0.0.132 script) with the 1.0.0.150 change "Essence Flux no longer reduces enemy
-- attack speed" (patch notes 1.0.0.150, riftpatchnotes.com; the 150 tooltip names only the damage and the allies' attack speed). The enemy
-- debuff the 132 script adds is left out. The damage (70-250, ratio 0.8, notes 1.0.0.146) is a BbScriptOverridesLine row.
-- Pulsefire Ezreal (skin 5): the hit draws Ezreal_Pulsefire_essenceflux_tar.troy (particle in the 150 client, preloaded by the 150 stub) in
-- place of Ezreal_essenceflux_tar.troy, same bone: 123 in the five LoLReplay replays of 1.0.0.151 with the skin, the plain one never.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Ezreal_essenceflux_tar.troy" }, Blocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "PulsefireSkin" } },
    { Function = BBIf, Params = { Src1Var = "PulsefireSkin", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "Ezreal_Pulsefire_essenceflux_tar.troy" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = "Matched" },
    } },
  } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "EzrealEssenceFluxMissile" }, Blocks = {} },
}

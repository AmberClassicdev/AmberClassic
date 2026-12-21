-- NOT RETAIL. XerathMageChains (1.0.0.132 script) with the effects of Xerath's skin 3 (IronForgeXerath, the DarkIron files), a skin of 1.0.0.133-150.
-- The 1.0.0.150 stub of this script preloads them beside the 132 names. No replay shows this skin, but Riot's server sends a skin's own
-- effects itself (Shadow Shyvana, Underworld Twisted Fate and Wildfire Zyra in the 1.0.0.150 to 152 replays): the pairing by name is a choice.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Xerath_Bolt_hit_tar.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "SkinID150" } },
      { Function = BBIf, Params = { Src1Var = "SkinID150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "Xerath_DarkIron_chains_hit.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "xerath_magechains_buf.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "SkinID150" } },
      { Function = BBIf, Params = { Src1Var = "SkinID150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "xerath_DarkIron_magechains_buf.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}

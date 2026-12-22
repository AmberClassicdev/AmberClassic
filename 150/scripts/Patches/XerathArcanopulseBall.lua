-- NOT RETAIL. XerathArcanopulseBall (1.0.0.132 script) with the effects of Xerath's skin 3 (IronForgeXerath, the DarkIron files), a skin of 1.0.0.133-150.
-- The 1.0.0.150 stub of this script preloads them beside the 132 names. No replay shows this skin, but Riot's server sends a skin's own
-- effects itself (Shadow Shyvana, Underworld Twisted Fate and Wildfire Zyra in the 1.0.0.150 to 152 replays): the pairing by name is a choice.
-- Riot's 1.0.0.151 replays send this effect with a direction toward the map's origin (18 of 18), which is what naming PosVar does.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Xerath_beam_cas.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "SkinID150" } },
      { Function = BBIf, Params = { Src1Var = "SkinID150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "Xerath_DarkIron_Beam_cas.troy", PosVar = "Owner" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched", Set = { PosVar = "Owner" } } } },
    } },
}

-- MaokaiSaplingMine, the buff of a Sapling Toss sapling (1.0.0.132 script), with the second "ready" indicator of 1.0.0.150. The 150 stub of
-- this buff preloads maokai_GRAVEsapling_rdy_indicator_green/red, which the 132 script does not know. Riot's server creates it on the sapling
-- together with maokai_sapling_rdy_indicator, each time, in the same group: 39 of 39 in the 1.0.0.150 replay, 159 of 159 in the 1.0.0.151 ones
-- (green to the sapling's team, red to the other, bound to the sapling on its bone Buffbone_Cstm_C_Eyes, the normal one on
-- BUFFBONE_CSTM_STEM_3). Both are removed when the buff ends, as the 132 script removes Particle to Particle4.
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "maokai_sapling_rdy_indicator_green.troy" },
    Blocks = {
      { Function = "Matched" },
      { Function = "Matched", Set = { EffectName = "maokai_GRAVEsapling_rdy_indicator_green.troy",
          EffectNameForOtherTeam = "maokai_GRAVEsapling_rdy_indicator_red.troy", BoneName = "Buffbone_Cstm_C_Eyes",
          EffectIDVar = "Particle5", EffectID2Var = "Particle6" } },
    } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle5", EffectIDVarTable = "InstanceVars" } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle6", EffectIDVarTable = "InstanceVars" } },
    } },
}

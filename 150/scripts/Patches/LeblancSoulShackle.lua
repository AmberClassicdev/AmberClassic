-- NOT RETAIL. LeblancSoulShackle (1.0.0.132 script, LeBlanc's Ethereal Chains). The chain starts at LeBlanc's chest bone on Riot's 150 server
-- (1.0.0.151 replays: 21 of 21), at her spine in the 132 script. The copy made by Mimic (LeblancSoulShackleM) kept the spine (3 of 3).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "leBlanc_shackle_chain_beam.troy" },
    Set = { TargetBoneName = "C_BUFFBONE_GLB_CHEST_LOC" } },
}

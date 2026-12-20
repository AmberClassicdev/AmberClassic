-- NOT RETAIL. RivenLightsaberMissileDebuff (1.0.0.132 script, the mark of Riven's Wind Slash). The script names its impacts
-- "exile_ult_mis_tar.troy " and "exile_ult_mis_tar_minion.troy " with a trailing space, and Riot's 1.0.0.150 server sent the names as they
-- stand: the 1.0.0.151 replays of 150/replays carry 0x0E5A36B0 and 0x077DE600 (23 and 27 of 30 Wind Slash casts), the hashes of the names with
-- their spaces, which name no particle of the client, so nothing was drawn. Our server trims the names (GameData.ParticleStem) and drew them.
-- For a 1:1 match the two creates go.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "exile_ult_mis_tar.troy " }, Blocks = {} },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "exile_ult_mis_tar_minion.troy " }, Blocks = {} },
}

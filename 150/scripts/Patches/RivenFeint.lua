-- NOT RETAIL. RivenFeint (1.0.0.132 script, Riven's Valor). The script names its dash effect "exile_E_mis.troy  " with two trailing spaces, and
-- Riot's 1.0.0.150 server sent that name as it stands: the effect hash of all 178 Valor casts in the 1.0.0.151 replays of 150/replays is
-- 0x06C429D0, the hash of the name with its spaces, which names no particle of the client, so nothing was drawn. Our server trims the name
-- (GameData.ParticleStem) and drew exile_E_mis. For a 1:1 match the create goes: the client drew nothing there.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "exile_E_mis.troy  " }, Blocks = {} },
}

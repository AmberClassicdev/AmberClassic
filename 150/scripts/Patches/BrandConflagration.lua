-- NOT RETAIL. BrandConflagration (1.0.0.132 script).
-- Zombie Brand (skin 4, added after 132): the 150 stub preloads _Zombie variants and Riot's 1.0.0.151 server sent them in place of the base
-- effects for that skin (replays, skin of the caster's CreateHero: BrandConflagration_buf_zombie 15 times). The shipped script's skin branch (3, Frost Brand) is kept.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "BrandConflagration_buf.troy" }, Count = 1, Blocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "BrandZombieSkin" } },
    { Function = BBIf, Params = { Src1Var = "BrandZombieSkin", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "BrandConflagration_buf_zombie.troy" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = "Matched" },
    } },
  } },
}

-- NOT RETAIL. BrandCritAttack (1.0.0.132 script).
-- Zombie Brand (skin 4, added after 132): the 150 stub preloads _Zombie variants and Riot's 1.0.0.151 server sent them in place of the base
-- effects for that skin (replays, skin of the caster's CreateHero: BrandCritAttack_Zombie_tar 42 times). The shipped script's skin branch (3, Frost Brand) is kept.
-- The bone on the target is Riot's (1.0.0.150/151 replays): no bone: BrandCritAttack_tar 231 of 231, the zombie name 42 of 42.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "BrandCritAttack_tar.troy" }, Count = 1, Blocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "BrandZombieSkin" } },
    { Function = BBIf, Params = { Src1Var = "BrandZombieSkin", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "BrandCritAttack_Zombie_tar.troy", BoneName = "" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = "Matched", Set = { BoneName = "" } },
    } },
  } },
}

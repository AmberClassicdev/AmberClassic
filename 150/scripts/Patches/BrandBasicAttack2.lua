-- NOT RETAIL. BrandBasicAttack2 (1.0.0.132 script).
-- Zombie Brand (skin 4, added after 132): the 150 stub preloads _Zombie variants and Riot's 1.0.0.151 server sent them in place of the base
-- effects for that skin (replays, skin of the caster's CreateHero: BrandBasicAttack_Zombie_tar 67 times). The shipped script's skin branch (3, Frost Brand) is kept.
-- The bone on the target is Riot's (1.0.0.150/151 replays): the zombie name 16 of 16; BrandBasicAttack_tar keeps the script's Spine, 85 of 85.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "BrandBasicAttack_tar.troy" }, Count = 1, Blocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "BrandZombieSkin" } },
    { Function = BBIf, Params = { Src1Var = "BrandZombieSkin", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "BrandBasicAttack_Zombie_tar.troy", BoneName = "C_BUFFBONE_GLB_CHEST_LOC" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = "Matched" },
    } },
  } },
}

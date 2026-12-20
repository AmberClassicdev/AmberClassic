-- NOT RETAIL. BrandWildfireMissile, Pyroclasm (R) (1.0.0.132 script) with the 1.0.0.144 changes (patch notes 1.0.0.144, riftpatchnotes.com): "Missile speed no
-- longer increases when hitting ablaze targets" and "If Pyroclasm strikes an ablaze target, the next bounce will now prioritize champions".
-- The 132 script bounces from an ablaze target with slot 4 (ExtraSpell5, BrandWildfireMissile2: the faster chain); the 1.0.0.150 Brand data
-- has no ExtraSpell5 to 8, and every bounce goes as slot 1 (BrandWildfireMissile, 1000 speed in the 150 data). From an ablaze target, the
-- bounce first looks among enemy champions only (the same shipped loop with champions alone); its DoOnce stops the general loop once it fired.
-- Zombie Brand (skin 4, added after 132): the 150 stub preloads _Zombie variants and Riot's 1.0.0.151 server sent them in place of the base
-- effects for that skin (replays, skin of the caster's CreateHero: BrandConflagration_Ult_tar_Zombie 22 times, on all 5 Pyroclasm casts). The shipped script's skin branch (3, Frost Brand) is kept.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellCast", Where = { SlotNumber = 4 }, Set = { SlotNumber = 1 }, Count = 2 },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBForEachUnitInTargetAreaRandom", Where = { Range = 600 },
    Blocks = {
      { Function = BBIfHasBuff, Params = { OwnerVar = "Target", AttackerVar = "Attacker", BuffName = "BrandAblaze" },
        SubBlocks = { { Function = "Matched", Set = { Flags = "AffectEnemies AffectHeroes " } } } },
      { Function = "Matched" },
    } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "BrandConflagration_tar.troy" }, Count = 2, Blocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "BrandZombieSkin" } },
    { Function = BBIf, Params = { Src1Var = "BrandZombieSkin", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "BrandConflagration_Ult_tar_Zombie.troy" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = "Matched" },
    } },
  } },
}

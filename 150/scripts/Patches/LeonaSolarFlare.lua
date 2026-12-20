-- NOT RETAIL. LeonaSolarFlare (1.0.0.132 script) with Iron Solari Leona (skin 3, leona_ironsolari.skn, a skin of 1.0.0.133-150): the
-- 1.0.0.150 stub preloads Leona_SolarFlare_IronSolari_tar, and Riot's server picks a skin's variant itself: the 1.0.0.151 replay 8e… with an
-- Iron Solari Leona sends it on 8 flares in place of Leona_SolarFlare_tar (the other 6 flares of that game, and every flare of the 7 games with
-- skin 0, keep Leona_SolarFlare_tar). The flare's buff sits on a TestCube that Leona puts down and adds (its caster).
Patches = {
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Leona_SolarFlare_tar.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "LeonaSkin150" } },
      { Function = BBIf, Params = { Src1Var = "LeonaSkin150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "Leona_SolarFlare_IronSolari_tar.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}

-- NOT RETAIL. Landslide (1.0.0.132 script). Glacial Malphite (skin 5, a skin of 1.0.0.133-150): the 1.0.0.150 stub preloads
-- malphite_glacial_landslide beside landslide_nova, and Riot's server sent it in place of the nova for that skin (1.0.0.151 replay 707c7a20,
-- one Malphite of each skin: 72 casts with Landslide_buf + Landslide_nova, 72 with Landslide_buf + Malphite_Glacial_Landslide; 1.0.0.152 replay
-- 4a5e7a61, skin 5 only: Malphite_Glacial_Landslide, no Landslide_nova). Same packet shape as the nova (bound to Malphite). The skin 2 branch stays.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "landslide_nova.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "MalphiteSkin150" } },
      { Function = BBIf, Params = { Src1Var = "MalphiteSkin150", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "Malphite_Glacial_Landslide.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}

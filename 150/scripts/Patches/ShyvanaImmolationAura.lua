-- NOT RETAIL. ShyvanaImmolationAura (1.0.0.132 script) with Shadow Shyvana's effects (skin 3, ShadowShyvana, a skin of 1.0.0.133-150).
-- The 1.0.0.150 stubs preload the _shadow variants beside the 132 names, and Riot's server picks them itself: in a 1.0.0.151 replay
-- (8e4cbf6b, CreateHero skin 3; 1.0.0.151 changed nothing of Shyvana) every effect of her kit goes out as its _Shadow variant, the plain names
-- never. The skin is read from the unit the 132 script takes the effect's team from (BBGetTeamID into TeamID).
-- Its attacks extend it four times, not five: V1.0.0.136 (Shyvana's patch history on the League of Legends wiki) "Each autoattack now extends the
-- duration of Burnout to a maximum of 4 seconds". Riot's replays burn up to the sixth second (187 of 264 casts) and not the seventh.
Patches = {
  { Global = "BuffOnHitUnitBuildingBlocks", Function = "BBIf", Where = { Src1Var = "HitCount", Value2 = 5 }, Count = 1, Set = { Value2 = 4 } },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "shyvana_scorchedEarth_unit_tar.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "SkinID150" } },
      { Function = BBIf, Params = { Src1Var = "SkinID150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "shyvana_scorchedEarth_unit_tar_Shadow.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "shyvana_scorchedEarth_unit_tar.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "SkinID150" } },
      { Function = BBIf, Params = { Src1Var = "SkinID150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "shyvana_scorchedEarth_unit_tar_Shadow.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}

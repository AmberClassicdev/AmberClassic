-- NOT RETAIL. GalioResoluteSmite (1.0.0.132 script).
-- Gatekeeper Galio (skin 4, a skin of 1.0.0.133-150): the 1.0.0.150 stubs preload the galio_gatekeeper_* variants and Riot's server picks
-- them itself (1.0.0.151 replay with an Order Galio of skin 4: 56 galio_gatekeeper_concussiveBlast_mis_tar and 94 each of _unit_tar and _unit_tar_02, none of the plain ones; skins 0 and 1 keep the plain ones).
Patches = {
  { Global = "SpellOnMissileEndBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "galio_concussiveBlast_mis_tar.troy" }, Count = 2, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "GalioSkin150" } },
      { Function = BBIf, Params = { Src1Var = "GalioSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "galio_gatekeeper_concussiveBlast_mis_tar.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "SpellOnMissileEndBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "galio_concussiveBlast_unit_tar.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "GalioSkin150" } },
      { Function = BBIf, Params = { Src1Var = "GalioSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "galio_gatekeeper_concussiveBlast_unit_tar.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "SpellOnMissileEndBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "galio_concussiveBlast_unit_tar_02.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "GalioSkin150" } },
      { Function = BBIf, Params = { Src1Var = "GalioSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "galio_gatekeeper_concussiveBlast_unit_tar_02.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}

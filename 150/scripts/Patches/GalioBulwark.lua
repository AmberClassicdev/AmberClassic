-- NOT RETAIL. GalioBulwark (1.0.0.132 script).
-- Gatekeeper Galio (skin 4, a skin of 1.0.0.133-150): the 1.0.0.150 stubs preload the galio_gatekeeper_* variants and Riot's server picks
-- them itself (1.0.0.151 replay with an Order Galio of skin 4: 6 galio_gatekeeper_bullwark_target_01 on the allies shielded, no galio_bullwark_target_shield_01; the _self one stays; skins 0 and 1 keep the plain ones).
-- The same skin plays its Spell2 clip from the script at each cast (0xAD, 13 of 13 casts of that replay; none on the 77 of skins 0 and 1).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Append = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "GalioSkin150" } },
      { Function = BBIf, Params = { Src1Var = "GalioSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBPlayAnimation, Params = { AnimationName = "Spell2", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = true, Lock = false } },
      } },
    } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "galio_bullwark_target_shield_01.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "GalioSkin150" } },
      { Function = BBIf, Params = { Src1Var = "GalioSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "galio_gatekeeper_bullwark_target_01.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}

-- NOT RETAIL. ShyvanaTransformDamage (1.0.0.132 script) with Shadow Shyvana's effects (skin 3, ShadowShyvana, a skin of 1.0.0.133-150).
-- The 1.0.0.150 stubs preload the _shadow variants beside the 132 names, and Riot's server picks them itself: in a 1.0.0.151 replay
-- (8e4cbf6b, CreateHero skin 3; 1.0.0.151 changed nothing of Shyvana) every effect of her kit seen goes out as its _Shadow variant, the plain names
-- never. Dragon's Descent hit nobody in that game: shyvana_ult_tar_shadow follows the same rule without being seen (choice). The skin is read from the unit the 132 script takes the effect's team from (BBGetTeamID into TeamID).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "shyvana_ult_tar.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "SkinID150" } },
      { Function = BBIf, Params = { Src1Var = "SkinID150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "shyvana_ult_tar_shadow.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}

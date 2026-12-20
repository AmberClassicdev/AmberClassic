-- NOT RETAIL. RenektonReignOfTheTyrant (1.0.0.132 script). Rune Wars Renekton (skin 4, a skin of 1.0.0.133-150): the 1.0.0.150 stub preloads
-- renektondominus_runewars_transform and _off, and Riot's server sent the first when the tyrant form came on and the second when it ended, in
-- place of the two RenektonDominus_transform of the other skins (1.0.0.151 replays 079770ba and 3f5d70b6, skin 4: 5 casts, 5 of each, both
-- bound to Renekton; skin 0 in 8078324e: 8 casts, 16 RenektonDominus_transform).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "RenektonDominus_transform" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "RenektonSkin150" } },
      { Function = BBIf, Params = { Src1Var = "RenektonSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "RenektonDominus_RuneWars_transform.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "RenektonDominus_transform" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "RenektonSkin150" } },
      { Function = BBIf, Params = { Src1Var = "RenektonSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "RenektonDominus_RuneWars_transform_off.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}

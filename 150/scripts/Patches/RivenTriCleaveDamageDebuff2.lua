-- NOT RETAIL. RivenTriCleaveDamageDebuff2 (1.0.0.132 script). Championship Riven (skin 4, riven_season2.skn; riven_s2 = season 2): the 1.0.0.150 stub preloads riven_s2_q_tar_03/04 beside exile_q_tar_03/04.
-- No replay has a skin 4 Riven; the swap follows the stub (a choice), as Riot's server swapped the bursts of the other skins
-- (RivenTriCleaveDamage.lua). Battle Bunny (skin 3) keeps the exile marks: Riot sent them for it (1.0.0.151 replay 0b45a6be).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "exile_Q_tar_03.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "RivenSkin150" } },
      { Function = BBIf, Params = { Src1Var = "RivenSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "Riven_S2_Q_tar_03.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "exile_Q_tar_04.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "RivenSkin150" } },
      { Function = BBIf, Params = { Src1Var = "RivenSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "Riven_S2_Q_tar_04.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}

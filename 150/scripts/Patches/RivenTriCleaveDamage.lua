-- NOT RETAIL. RivenTriCleaveDamage (1.0.0.132 script). Battle Bunny Riven (skin 3) and Championship Riven (skin 4, riven_season2.skn; riven_s2 = season 2): the 1.0.0.150 stub preloads
-- the bunny and riven_s2 bursts of Broken Wings beside the exile ones, and Riot's server sent the skin's burst in place of the base one
-- (1.0.0.151 replay 0b45a6be, skin 3: exile_bunny_Q_01/02/03_detonate 31/32/31, bunny_Q_02_detonate_ult 7, bunny_Q_03_detonate_ult 3, no
-- exile_Q_*_detonate). For skin 3 the stub's set matches the base one name for name (bunny_Q_02_detonate_ult for the first two ult strikes,
-- as exile_Q_02_detonate_ult). No replay has a skin 4 Riven: its names follow the stub's preloads, where the first two ult strikes get
-- riven_s2_q_01_detonate_ult (the stub preloads no riven_s2_q_02_detonate_ult) (a choice).
Patches = {
  { Global = "BuffOnMoveFailureBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "exile_Q_03_detonate_ult.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "RivenSkin150" } },
      { Function = BBIf, Params = { Src1Var = "RivenSkin150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "bunny_Q_03_detonate_ult.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "RivenSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = "Matched", Set = { EffectName = "Riven_S2_Q_03_detonate_ult.troy" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
      } },
    } },
  { Global = "BuffOnMoveFailureBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "exile_Q_03_detonate.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "RivenSkin150" } },
      { Function = BBIf, Params = { Src1Var = "RivenSkin150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "exile_bunny_Q_03_detonate.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "RivenSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = "Matched", Set = { EffectName = "Riven_S2_Q_03_detonate.troy" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
      } },
    } },
  { Global = "BuffOnMoveSuccessBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "exile_Q_03_detonate_ult.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "RivenSkin150" } },
      { Function = BBIf, Params = { Src1Var = "RivenSkin150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "bunny_Q_03_detonate_ult.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "RivenSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = "Matched", Set = { EffectName = "Riven_S2_Q_03_detonate_ult.troy" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
      } },
    } },
  { Global = "BuffOnMoveSuccessBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "exile_Q_03_detonate.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "RivenSkin150" } },
      { Function = BBIf, Params = { Src1Var = "RivenSkin150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "exile_bunny_Q_03_detonate.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "RivenSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = "Matched", Set = { EffectName = "Riven_S2_Q_03_detonate.troy" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
      } },
    } },
  { Global = "BuffOnMoveSuccessBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "exile_Q_02_detonate_ult.troy" }, Count = 2, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "RivenSkin150" } },
      { Function = BBIf, Params = { Src1Var = "RivenSkin150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "bunny_Q_02_detonate_ult.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "RivenSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = "Matched", Set = { EffectName = "Riven_S2_Q_01_detonate_ult.troy" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
      } },
    } },
  { Global = "BuffOnMoveSuccessBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "exile_Q_02_detonate.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "RivenSkin150" } },
      { Function = BBIf, Params = { Src1Var = "RivenSkin150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "exile_bunny_Q_02_detonate.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "RivenSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = "Matched", Set = { EffectName = "Riven_S2_Q_02_detonate.troy" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
      } },
    } },
  { Global = "BuffOnMoveSuccessBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "exile_Q_01_detonate.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "RivenSkin150" } },
      { Function = BBIf, Params = { Src1Var = "RivenSkin150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "exile_bunny_Q_01_detonate.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "RivenSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = "Matched", Set = { EffectName = "Riven_S2_Q_01_detonate.troy" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
      } },
    } },
}

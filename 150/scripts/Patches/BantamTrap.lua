-- NOT RETAIL. BantamTrap (1.0.0.132 script) with Panda Teemo's mushroom (skin 7, PandaTeemo, a skin of 1.0.0.133-150). The 1.0.0.150 stub
-- preloads teemo_panda_shroommine.troy beside ShroomMine.troy; Riot's server sends a skin's variant itself (Shadow Shyvana and Underworld
-- Twisted Fate in the 1.0.0.150/151 replays). The 132 script already reads the mushroom's skin into InstanceVars.TeemoSkinID when the trap
-- arms (its own fade for skins 4 and 5): the burst takes the panda variant when that skin is 7. No replay shows this skin (choice).
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "ShroomMine.troy" }, Blocks = {
      { Function = BBIf, Params = { Src1Var = "TeemoSkinID", Src1VarTable = "InstanceVars", Value2 = 7, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "teemo_panda_shroommine.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}

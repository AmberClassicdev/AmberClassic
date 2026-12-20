-- NOT RETAIL. UrgotSwapDef (1.0.0.132 script) with Battlecast Urgot's effects (skin 3, BattlecastUrgot, a skin of 1.0.0.133-150). The 1.0.0.150
-- stub preloads the _battlecast variant beside the 132 name; Riot's server sends a skin's variant itself (Shadow Shyvana and Underworld
-- Twisted Fate in the 1.0.0.150/151 replays). No replay shows this skin: the pairing by name is a choice.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "UrgotSwapDef.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "SkinID150" } },
      { Function = BBIf, Params = { Src1Var = "SkinID150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "urgotswapdef_battlecast.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}

-- NOT RETAIL. SwainDampeningFieldMana (1.0.0.132 script) with Grand Admiral Swain's effects (skin 3, GrandAdmiralSwain, a skin of 1.0.0.133-150).
-- The 1.0.0.150 stub of this script preloads them beside the 132 names. No replay shows this skin, but Riot's server sends a skin's own
-- effects itself (Shadow Shyvana, Underworld Twisted Fate and Wildfire Zyra in the 1.0.0.150 to 152 replays): the pairing by name is a choice.
Patches = {
  { Global = "BuffOnKillBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "NeutralMonster_buf.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "SkinID150" } },
      { Function = BBIf, Params = { Src1Var = "SkinID150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "Swain_Grand_buf.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}

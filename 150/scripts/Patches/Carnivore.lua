-- NOT RETAIL. Carnivore (1.0.0.132 script). Battlecast Prime Cho'Gath (skin 5; particle in the 150 client, preloaded by the 150 stub):
-- the heal on a kill draws Chogath_Battlecast_heal.troy in place of EternalThirst_buf.troy, in the same form (bound to Cho'Gath, target the
-- killed unit): 193 sent in the two 1.0.0.151 replays with the skin, where EternalThirst_buf.troy is never sent (same protocol, no
-- Cho'Gath change in the 151 notes).
Patches = {
  { Global = "BuffOnKillBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "EternalThirst_buf.troy" }, Blocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ChogathSkin" } },
    { Function = BBIf, Params = { Src1Var = "ChogathSkin", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "Chogath_Battlecast_heal.troy" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = "Matched" },
    } },
  } },
}

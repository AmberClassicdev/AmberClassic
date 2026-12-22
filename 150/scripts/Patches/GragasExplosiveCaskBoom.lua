-- NOT RETAIL. GragasExplosiveCaskBoom (1.0.0.132 script).
-- Vandal Gragas (skin 5, Gragas_vandals.skn, a skin of 1.0.0.133-150): the 1.0.0.150 stub preloads gragas_caskboom_vandal beside the
-- Classy ones (skin 4) that this script already picks, and Riot's server picks a skin's variant itself (1.0.0.151 replays: Classy Gragas, skin 4,
-- 3 gragas_caskboom_classy, none of the plain one). No replay has a Vandal Gragas; the swap is made where the script reads its skin, as for Classy.
-- Riot's 1.0.0.150/151 replays: the explosion's target point is Gragas, its target object, not the blast (15 of 15); the direction is unchanged.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "gragas_caskboom_classy.troy" }, Count = 2,
    Set = { TargetPosVar = "Owner" } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "gragas_caskboom.troy" }, Count = 2, Blocks = {
      { Function = BBIf, Params = { Src1Var = "GragasSkinID", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "gragas_caskboom_vandal.troy", TargetPosVar = "Owner" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched", Set = { TargetPosVar = "Owner" } } } },
    } },
}

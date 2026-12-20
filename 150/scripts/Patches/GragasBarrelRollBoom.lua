-- NOT RETAIL. GragasBarrelRollBoom (1.0.0.132 script, which still runs on 1.0.0.150) with the gameplay globals of the 1.0.0.150 release's own stub of
-- this script: PersistsThroughDeath = true. The stub ships no code, but it does set these, and the 1.0.0.132 script does not.
-- Vandal Gragas (skin 5, Gragas_vandals.skn, a skin of 1.0.0.133-150): the 1.0.0.150 stub preloads gragas_barrelboom_vandal and gragas_barrelfoam_vandal beside the
-- Classy ones (skin 4) that this script already picks, and Riot's server picks a skin's variant itself (1.0.0.151 replays: Classy Gragas, skin 4,
-- 69 gragas_barrelboom_classy and gragas_barrelfoam_classy, none of the plain ones). No replay has a Vandal Gragas; the swap is made where the script reads its skin, as for Classy.
Patches = {
  { Global = "PersistsThroughDeath", Value = true, New = true },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "gragas_barrelboom.troy" }, Count = 2, Blocks = {
      { Function = BBIf, Params = { Src1Var = "GragasSkinID", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "gragas_barrelboom_vandal.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "gragas_barrelfoam.troy" }, Count = 2, Blocks = {
      { Function = BBIf, Params = { Src1Var = "SkinID", Src1VarTable = "InstanceVars", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "gragas_barrelfoam_vandal.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}

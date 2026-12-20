-- NOT RETAIL. TormentedSoil (1.0.0.132 script, which still runs on 1.0.0.150) with the gameplay globals of the 1.0.0.150 release's own stub of
-- this script: PersistsThroughDeath = true. The stub ships no code, but it does set these, and the 1.0.0.132 script does not.
-- Blackthorn Morgana (skin 4, a skin of 1.0.0.133-150): the stub preloads morgana_blackthorn_puddle_green/red_tar, and Riot's server sent
-- them in place of TormentedSoil_green/red_tar for that skin (1.0.0.151 replay 7a320c51: 81 Morgana_Blackthorn_Puddle_Green_Tar for 81 casts,
-- no TormentedSoil_*_tar; the spectator feed carries one team's puddle). The red one follows the green one's pattern (not seen in a replay).
Patches = {
  { Global = "PersistsThroughDeath", Value = true, New = true },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "TormentedSoil_green_tar.troy" }, Count = 1, Blocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "MorganaSkin150" } },
    { Function = BBIf, Params = { Src1Var = "MorganaSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "Morgana_Blackthorn_Puddle_Green_Tar.troy", EffectNameForOtherTeam = "Morgana_Blackthorn_Puddle_Red_Tar.troy" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
  } },
}

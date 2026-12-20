-- NOT RETAIL. UnstoppableForceStun (1.0.0.132 script). Glacial Malphite (skin 5, a skin of 1.0.0.133-150): the 1.0.0.150 stub preloads
-- malphite_glacial_unstoppableforce_stun, and Riot's server sent it in place of UnstoppableForce_stun for that skin (1.0.0.151 replay
-- 707c7a20: 7 Malphite_Glacial_UnstoppableForce_stun, 6 UnstoppableForce_stun from the other Malphite; 1.0.0.152 replay 4a5e7a61, skin 5 only:
-- no UnstoppableForce_stun). Same shape (bound to the stunned unit).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "UnstoppableForce_stun.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "MalphiteSkin150" } },
      { Function = BBIf, Params = { Src1Var = "MalphiteSkin150", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "Malphite_Glacial_UnstoppableForce_stun.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}

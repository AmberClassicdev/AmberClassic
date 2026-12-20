-- NOT RETAIL. AsheSpiritOfTheHawkCast, Hawkshot (1.0.0.132 script). The hawk's end burst goes out with no target unit, as Riot's server sent it
-- (bowmaster_frostHawk_terminate.troy and _02: target 0, unbound, 56 of 56 each in the 150/151 replays).
-- Skins: the 150 stub preloads a variant per skin added after 132, and Riot's 1.0.0.151 server sent them (replays, skin of the caster's
-- CreateHero): _frelQueen for Freljord Ashe (1, 5 of 5 casts) and Queen Ashe (4, 12 of 14), _sherWoad for Sherwood Forest Ashe (2, 15 of 21).
-- Woad Ashe (3) taking _sherWoad and Amethyst Ashe (5) _amethyst follow the names only: no replay has those skins.
Patches = {
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "bowmaster_frostHawk_terminate.troy" }, Set = { TargetObjectVar = "Nothing" }, Count = 1 },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "bowmaster_frostHawk_terminate_02.troy" }, Set = { TargetObjectVar = "Nothing" }, Count = 1 },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "bowmaster_frostHawk_terminate.troy" }, Count = 1, Blocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "AsheSkin" } },
    { Function = BBIf, Params = { Src1Var = "AsheSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "bowmaster_frostHawk_terminate_frelQueen.troy" } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "AsheSkin", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "bowmaster_frostHawk_terminate_frelQueen.troy" } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "AsheSkin", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "bowmaster_frostHawk_terminate_sherWoad.troy" } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "AsheSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "bowmaster_frostHawk_terminate_sherWoad.troy" } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "AsheSkin", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "bowmaster_frostHawk_terminate_amethyst.troy" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = "Matched" },
    } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "bowmaster_frostHawk_terminate_02.troy" }, Count = 1, Blocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "AsheSkin" } },
    { Function = BBIf, Params = { Src1Var = "AsheSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "bowmaster_frostHawk_terminate_frelQueen_02.troy" } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "AsheSkin", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "bowmaster_frostHawk_terminate_frelQueen_02.troy" } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "AsheSkin", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "bowmaster_frostHawk_terminate_sherWoad_02.troy" } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "AsheSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "bowmaster_frostHawk_terminate_sherWoad_02.troy" } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "AsheSkin", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "bowmaster_frostHawk_terminate_amethyst_02.troy" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = "Matched" },
    } },
  } },
}

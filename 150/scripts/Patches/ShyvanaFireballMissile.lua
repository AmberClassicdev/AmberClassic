-- NOT RETAIL. ShyvanaFireballMissile (1.0.0.132 script) with Shadow Shyvana's effects (skin 3, ShadowShyvana, a skin of 1.0.0.133-150).
-- The 1.0.0.150 stubs preload the _shadow variants beside the 132 names, and Riot's server picks them itself: in a 1.0.0.151 replay
-- (8e4cbf6b, CreateHero skin 3; 1.0.0.151 changed nothing of Shyvana) every effect of her kit goes out as its _Shadow variant, the plain names
-- never. The skin is read from the unit the 132 script takes the effect's team from (BBGetTeamID into TeamID).
Patches = {
  { Global = "BuffOnBeingHitBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "shyvana_flameBreath_reignite.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Caster", SkinIDVar = "SkinID150" } },
      { Function = BBIf, Params = { Src1Var = "SkinID150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "shyvana_flameBreath_reignite_shadow.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "shyvana_flameBreath_dragon_burn.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "SkinID150" } },
      { Function = BBIf, Params = { Src1Var = "SkinID150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "shyvana_flameBreath_dragon_burn_Shadow.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "shyvana_flameBreath_tar_02.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "SkinID150" } },
      { Function = BBIf, Params = { Src1Var = "SkinID150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "shyvana_flameBreath_tar_Shadow.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "shyvana_flameBreath_indicator.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "SkinID150" } },
      { Function = BBIf, Params = { Src1Var = "SkinID150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "shyvana_flameBreath_indicator_Shadow.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  -- Riot's BuffAdd2 of ShyvanaFireballMissile (the armor reduction of Flame Breath) carries BUFF_Shred, 27 (150/151 replays, 231 adds).
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "ShyvanaFireballMissile" }, Count = 3,
    Set = { BuffType = BUFF_Shred } },
}

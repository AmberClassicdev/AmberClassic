-- NOT RETAIL. Feast (1.0.0.132 script). Battlecast Prime Cho'Gath (skin 5; particles in the 150 client, preloaded by the 150 stub of
-- Feast: chogath_battlecast_audio_feast1 / 3 / 6, _textureswap, _eye_glow_l / _r, _red_glow).
-- Seen in the two 1.0.0.151 replays with the skin (both recorded by a player, so only what that player saw; same protocol, no Cho'Gath
-- change in the 151 notes): Chogath_Battlecast_audio_feast1.troy on Cho'Gath with his first stack (once), and, three times, the four
-- lasting effects together on a Cho'Gath who is at six stacks or reaches them within a second: Chogath_Battlecast_textureswap.troy (no
-- bone), Chogath_Battlecast_Eye_Glow_L / _R.troy on BUFFBONE_CSTM_EYE_L / _R and Chogath_Battlecast_Red_Glow.troy on root.
-- Reconstruction from those and from the preload names: the sounds 1, 3 and 6 go with the first, third and sixth stack, the four lasting
-- effects come with the sixth stack and leave when a stack is lost. Not sent: chogath_battlecast_vents.troy, which Riot's server sent per
-- stack on the armorplate bones and which has no file in the 150 client; the clip "Stacked" Riot played five times (rule not found).
-- Every skin: chogath_feast_sign.troy on the devoured unit is gone. The 132 stub preloads it, the 150 stub does not, and Riot's server never
-- sent it (nine 1.0.0.151 games with Cho'Gath, 78 feast_tar.troy).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "chogath_feast_sign.troy" }, Blocks = {} },
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ChogathSkin" } },
    { Function = BBIf, Params = { Src1Var = "ChogathSkin", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBGetBuffCountFromCaster, Params = { CasterVar = "Owner", BuffName = "Feast", DestVar = "BattlecastStacks", TargetVar = "Owner" } },
      { Function = BBIf, Params = { Src1Var = "BattlecastStacks", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Battlecast_audio_feast1.troy", Flags = 0, EffectIDVar = "BattlecastAudio", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "BattlecastStacks", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Battlecast_audio_feast3.troy", Flags = 0, EffectIDVar = "BattlecastAudio", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "BattlecastStacks", Value2 = 6, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Battlecast_audio_feast6.troy", Flags = 0, EffectIDVar = "BattlecastAudio", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Battlecast_textureswap.troy", Flags = 0, EffectIDVar = "BattlecastSwap", EffectIDVarTable = "CharVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Battlecast_Eye_Glow_L.troy", Flags = 0, EffectIDVar = "BattlecastEyeL", EffectIDVarTable = "CharVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, BoneName = "BUFFBONE_CSTM_EYE_L" } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Battlecast_Eye_Glow_R.troy", Flags = 0, EffectIDVar = "BattlecastEyeR", EffectIDVarTable = "CharVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, BoneName = "BUFFBONE_CSTM_EYE_R" } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Battlecast_Red_Glow.troy", Flags = 0, EffectIDVar = "BattlecastGlow", EffectIDVarTable = "CharVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, BoneName = "root" } },
        { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "BattlecastMax", SrcValue = 1 } },
      } },
    } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "BattlecastMax", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "BattlecastMax", SrcValue = 0 } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "BattlecastSwap", EffectIDVarTable = "CharVars" } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "BattlecastEyeL", EffectIDVarTable = "CharVars" } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "BattlecastEyeR", EffectIDVarTable = "CharVars" } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "BattlecastGlow", EffectIDVarTable = "CharVars" } },
    } },
  } },
}

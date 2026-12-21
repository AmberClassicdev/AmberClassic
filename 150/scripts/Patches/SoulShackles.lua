-- NOT RETAIL. SoulShackles (1.0.0.132 script). Blackthorn Morgana (skin 4, a skin of 1.0.0.133-150): the 1.0.0.150 stub preloads
-- morgana_blackthorn_soulshackle_buf/_tar beside the base ones, and Riot's server sent the variants in place of them for that skin
-- (1.0.0.151 replay 7a320c51: 9 Morgana_Blackthorn_SoulShackle_buf, 9 _tar, 9 SoulShackle_beam, no SoulShackle_buf or SoulShackle_tar).
-- Server torches taken over as in DarkBindingMissile.lua; the beam has no variant and stays, from Morgana's chest bone
-- (1.0.0.150/151 replays: 75 of 75) where the 132 script names her spine.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "SoulShackle_beam.troy" },
    Set = { TargetBoneName = "C_BUFFBONE_GLB_CHEST_LOC" } },
  { Global = "AutoBuffActivateEffect", Value = "" },
  { Global = "AutoBuffActivateEffect2", Value = "" },
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "MorganaSkin150" } },
    { Function = BBIf, Params = { Src1Var = "MorganaSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Morgana_Blackthorn_SoulShackle_buf.troy", Flags = 0, EffectIDVar = "SkinTorch150_1", EffectIDVarTable = "InstanceVars", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Morgana_Blackthorn_SoulShackle_tar.troy", Flags = 0, EffectIDVar = "SkinTorch150_2", EffectIDVarTable = "InstanceVars", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "SoulShackle_buf.troy", Flags = 0, EffectIDVar = "SkinTorch150_1", EffectIDVarTable = "InstanceVars", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "SoulShackle_tar.troy", Flags = 0, EffectIDVar = "SkinTorch150_2", EffectIDVarTable = "InstanceVars", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SkinTorch150_1", EffectIDVarTable = "InstanceVars" } },
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SkinTorch150_2", EffectIDVarTable = "InstanceVars" } },
  } },
}

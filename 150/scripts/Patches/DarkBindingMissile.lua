-- NOT RETAIL. DarkBindingMissile (1.0.0.132 script). Blackthorn Morgana (skin 4, a skin of 1.0.0.133-150): the 1.0.0.150 stub preloads
-- morgana_blackthorn_darkbinding_tar beside darkbinding_tar, and Riot's server sent the variant in place of the base binding for that skin
-- (1.0.0.151 replay 7a320c51, Morgana skin 4: 35 Morgana_Blackthorn_DarkBinding_tar, no DarkBinding_tar). The binding is one of the server
-- torches (GameDataPaths.Merge150.ServerTorchesOfTheScript); this patch sets the slot itself, so it draws the torch with the skin's choice.
Patches = {
  { Global = "AutoBuffActivateEffect", Value = "" },
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "MorganaSkin150" } },
    { Function = BBIf, Params = { Src1Var = "MorganaSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", TargetObjectVar = "Owner", EffectName = "Morgana_Blackthorn_DarkBinding_tar.troy", Flags = 0, EffectIDVar = "SkinTorch150_1", EffectIDVarTable = "InstanceVars", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", TargetObjectVar = "Owner", EffectName = "DarkBinding_tar.troy", Flags = 0, EffectIDVar = "SkinTorch150_1", EffectIDVarTable = "InstanceVars", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SkinTorch150_1", EffectIDVarTable = "InstanceVars" } },
  } },
}

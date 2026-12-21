-- Nautilus, Staggering Blow: the root (see NautilusPassive.lua). NOT RETAIL: written for Amberline.
-- Skins: the 1.0.0.150 stub preloads a variant of these effects per skin; the server picks it by BBGetSkinID (index of the character file:
-- 1 nautilus_Submarine = _submarine, 2 nautilus_Subterranean = _terranian, 3 nautilus_astronaut = _Astro). A skin without a variant keeps the base name.
OnBuffActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
  { Function = BBApplyAssistMarker, Params = { Duration = 10, TargetVar = "Owner", SourceVar = "Attacker" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "NautilusSkin" } },
  { Function = BBIf, Params = { Src1Var = "NautilusSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_Astro_passive_root.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "RootParticle", EffectIDVarTable = "InstanceVars" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_passive_root_02.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, BindFlexToOwnerPAR = true, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "RootParticle", EffectIDVarTable = "InstanceVars" } },
  } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "RootParticle", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanMove } },
}

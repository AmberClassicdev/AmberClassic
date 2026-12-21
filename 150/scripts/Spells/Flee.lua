-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only: globalterrify.troy, "Terrify.dds").
-- The fear of 1.0.0.150 that runs straight away from its source (Hecarim's Onslaught of Shadows). Riot's 1.0.0.151 spectator replays put
-- GlobalTerrify.troy on every unit that got the buff (40 effects: bound to the unit, target the unit, target bone "head", flags 0x20,
-- package [Shared]) and killed it when the buff ended. The unit's AI script does the running (OnFleeBegin); no casting, as the Fear script.
local NoCast = { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanCast } }
OnBuffActivateBuildingBlocks = {
  NoCast,
  { Function = BBApplyAssistMarker, Params = { Duration = 10, TargetVar = "Owner", SourceVar = "Attacker" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "GlobalTerrify.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", TargetBoneName = "head", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Terror", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = { NoCast }
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanCast } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Terror", EffectIDVarTable = "InstanceVars" } },
}

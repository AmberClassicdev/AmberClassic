-- NOT RETAIL. Blade of the Ruined King's stolen speed (1.0.0.150): InstanceVars.Stolen, 30% of the target's movement speed when the
-- active hit, as flat speed for 2 seconds. Numbers: the item description of patch 1.0.0.150 (wiki item page of that patch).
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Stolen", RequiredVarTable = "InstanceVars" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "global_haste.troy", Flags = 0, EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncFlatMovementSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Stolen", DeltaVarTable = "InstanceVars" } },
}

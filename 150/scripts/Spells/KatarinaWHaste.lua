-- NOT RETAIL. Sinister Steel's movement speed (1.0.0.150): InstanceVars.MoveSpeed, set by KatarinaW. Globals are the 150 file's.
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "MoveSpeed", RequiredVarTable = "InstanceVars"}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "global_haste.troy", Flags = 0, EffectIDVar = "Haste",
    EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Haste", EffectIDVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", DeltaVar = "MoveSpeed", DeltaVarTable = "InstanceVars",
    Delta = 0}},
}
PreLoadBuildingBlocks = {{Function = BBPreloadParticle, Params = {Name = "global_haste.troy"}}}

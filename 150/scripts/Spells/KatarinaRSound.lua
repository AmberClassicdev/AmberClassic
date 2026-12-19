-- NOT RETAIL. Death Lotus' channel effect (1.0.0.150), from the 1.0.0.132 DeathLotusSound buff with the 150 effect names.
OnBuffActivateBuildingBlocks = {
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "katarina_deathlotus_cas.troy", Flags = 0, EffectIDVar = "Lotus",
    EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Lotus", EffectIDVarTable = "InstanceVars"}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "katarina_deathlotus_empty.troy", Flags = 0, EffectIDVar = "Empty",
    TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
    FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
PreLoadBuildingBlocks = {
  {Function = BBPreloadParticle, Params = {Name = "katarina_deathlotus_cas.troy"}},
  {Function = BBPreloadParticle, Params = {Name = "katarina_deathlotus_empty.troy"}},
}

-- NOT RETAIL. Bouncing Blade's mark (1.0.0.150): 4 s on each unit the blade hits (1.0.0.145 notes). Katarina's next spell or basic attack
-- on the unit detonates it through KatarinaQMarkSpellShieldCheck. Globals and effect names are the 150 file's.
OnBuffActivateBuildingBlocks = {
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "katarina_daggered.troy", Flags = 0, EffectIDVar = "Mark",
    EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Mark", EffectIDVarTable = "InstanceVars"}},
}
PreLoadBuildingBlocks = {
  {Function = BBPreloadParticle, Params = {Name = "katarina_daggered.troy"}},
  {Function = BBPreloadParticle, Params = {Name = "katarina_enhanced2.troy"}},
}

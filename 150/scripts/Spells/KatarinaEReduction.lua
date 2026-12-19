-- NOT RETAIL. Shunpo's damage reduction (1.0.0.150): InstanceVars.Reduction (KatarinaE Effect2 percent, set by KatarinaE) off physical and magic damage, as the
-- 1.0.0.132 ShadowStepDodge buff did. The effect name is the 150 file's preload.
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "Reduction", RequiredVarTable = "InstanceVars"}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "katarina_e_buf.troy", Flags = 0, EffectIDVar = "Buf",
    EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Buf", EffectIDVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncPercentPhysicalReduction, TargetVar = "Owner", DeltaVar = "Reduction", DeltaVarTable = "InstanceVars",
    Delta = 0}},
  {Function = BBIncStat, Params = {Stat = IncPercentMagicReduction, TargetVar = "Owner", DeltaVar = "Reduction", DeltaVarTable = "InstanceVars",
    Delta = 0}},
}
PreLoadBuildingBlocks = {{Function = BBPreloadParticle, Params = {Name = "katarina_e_buf.troy"}}}

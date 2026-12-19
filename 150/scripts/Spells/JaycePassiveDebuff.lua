-- NOT RETAIL. Mercury Cannon's shred, 1.0.0.150: InstanceVars.Shred (negative, a fraction), set by JaycePassiveRangedAttack.
-- The 150 file of this buff preloads Jarvan IV's two shred effects (jarvandragonstrike_debuff.troy, jarvandragonstrike_hit.troy); they are
-- drawn as the 1.0.0.132 JarvanIVDragonStrikeDebuff draws them: the mark on the unit while the shred lasts, the hit once.
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "Shred", RequiredVarTable = "InstanceVars"}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "jarvandragonstrike_debuff.troy", Flags = 0, EffectIDVar = "Mark", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "jarvandragonstrike_hit.troy", Flags = 0, EffectIDVar = "Hit", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Mark", EffectIDVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncPercentArmorMod, TargetVar = "Owner", DeltaVar = "Shred", DeltaVarTable = "InstanceVars", Delta = 0}},
  {Function = BBIncStat, Params = {Stat = IncPercentSpellBlockMod, TargetVar = "Owner", DeltaVar = "Shred", DeltaVarTable = "InstanceVars", Delta = 0}},
}

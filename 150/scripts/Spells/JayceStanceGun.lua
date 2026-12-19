-- NOT RETAIL. Mercury Cannon stance, 1.0.0.150. Jayce's attack range goes from the hammer's 125 (his character data) to 500: +375, the
-- RiotZed public source's number (the 150 data does not hold the cannon's range).
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncFlatAttackRangeMod, TargetVar = "Owner", Delta = 375}},
}
-- The stance draws jayce_stance_range.troy and jayce_stance_range_hammer.troy on the weapon (BUFFBONE_CSTM_WEAPON_1) for as long as it lasts: the 150 file of this buff preloads
-- them and nothing says where or when; the bone and the lifetime are this file's choice.
OnBuffActivateBuildingBlocks = {
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "jayce_stance_range.troy", Flags = 0, EffectIDVar = "Glow", EffectIDVarTable = "InstanceVars",
    BoneName = "BUFFBONE_CSTM_WEAPON_1", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "jayce_stance_range_hammer.troy", Flags = 0, EffectIDVar = "Beam", EffectIDVarTable = "InstanceVars",
    BoneName = "BUFFBONE_CSTM_WEAPON_1", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Glow", EffectIDVarTable = "InstanceVars"}},
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Beam", EffectIDVarTable = "InstanceVars"}},
}

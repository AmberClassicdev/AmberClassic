-- NOT RETAIL. Mercury Cannon stance, 1.0.0.150. Jayce's attack range goes from the hammer's 125 (his character data) to 500: +375, the
-- RiotZed public source's number (the 150 data does not hold the cannon's range).
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncFlatAttackRangeMod, TargetVar = "Owner", Delta = 375}},
}
-- The stance draws jayce_stance_range.troy on the right shoulder pad ("R_ShoudlerPad", the skeleton's spelling) and
-- jayce_stance_range_hammer.troy on the weapon (Buffbone_Cstm_Weapon_1), the bones Riot's 1.0.0.151 server named (replays of 151 games; Jayce
-- has no change in 151). The 150 file of this buff preloads both; the lifetime (the stance's) is this file's choice.
OnBuffActivateBuildingBlocks = {
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", PosVar = "Owner", EffectName = "jayce_stance_range.troy", Flags = 0, EffectIDVar = "Glow", EffectIDVarTable = "InstanceVars",
    BoneName = "R_ShoudlerPad", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", PosVar = "Owner", EffectName = "jayce_stance_range_hammer.troy", Flags = 0, EffectIDVar = "Beam", EffectIDVarTable = "InstanceVars",
    BoneName = "Buffbone_Cstm_Weapon_1", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Glow", EffectIDVarTable = "InstanceVars"}},
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Beam", EffectIDVarTable = "InstanceVars"}},
}

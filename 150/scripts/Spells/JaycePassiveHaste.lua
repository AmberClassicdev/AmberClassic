-- NOT RETAIL. Jayce's passive, 1.0.0.150: 40 movement speed and no unit collision for 1.25 s after each transform (150 passive text).
-- While it lasts jayce_model_swap_buff_melee.troy (hammer in hand) or jayce_model_swap_buff_range.troy (cannon) is on his bone "root": the
-- two effects and the bone the 150 file of this buff preloads; which goes with which stance is read from their names.
OnBuffActivateBuildingBlocks = {
  {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "JayceStanceHammer"}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "jayce_model_swap_buff_melee.troy", Flags = 0, EffectIDVar = "Glow", EffectIDVarTable = "InstanceVars", BoneName = "root", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "jayce_model_swap_buff_range.troy", Flags = 0, EffectIDVar = "Glow", EffectIDVarTable = "InstanceVars", BoneName = "root", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncFlatMovementSpeedMod, TargetVar = "Owner", Delta = 40}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetGhosted}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = false, Status = SetGhosted}},
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Glow", EffectIDVarTable = "InstanceVars"}},
}

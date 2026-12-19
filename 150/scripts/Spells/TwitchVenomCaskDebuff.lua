-- NOT RETAIL. Venom Cask's slow (1.0.0.150): InstanceVars.MoveSpeedMod (negative, set by TwitchVenomCaskMissile), applied as the 1.0.0.132
-- Slow buff applies it, with the 150 file's debuff effect.
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "MoveSpeedMod", RequiredVarTable = "InstanceVars"}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "twitch_venom_debuff_buf.troy", Flags = 0, EffectIDVar = "Debuff",
    EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Debuff", EffectIDVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", DeltaVar = "MoveSpeedMod",
    DeltaVarTable = "InstanceVars", Delta = 0}},
}

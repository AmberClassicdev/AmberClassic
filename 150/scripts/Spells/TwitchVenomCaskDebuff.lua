-- NOT RETAIL. Venom Cask's slow (1.0.0.150): InstanceVars.MoveSpeedMod (negative, set by TwitchVenomCaskMissile), added to the holder's bonuses, with the 150 file's debuff effect.
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "MoveSpeedMod", RequiredVarTable = "InstanceVars"}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "twitch_venom_debuff_buf.troy", Flags = 0, EffectIDVar = "Debuff",
    EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Debuff", EffectIDVarTable = "InstanceVars"}},
}
-- The additive stat, added to the holder's own bonuses, not a multiplicative slow: Riot's replays (1.0.0.151, replicated speeds) leave
-- 0.755, 15 of 70, where a multiplicative slow leaves the same share on everyone.
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", DeltaVar = "MoveSpeedMod",
    DeltaVarTable = "InstanceVars", Delta = 0}},
}

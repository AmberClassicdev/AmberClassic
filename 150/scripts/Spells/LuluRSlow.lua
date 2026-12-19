-- Lulu, Wild Growth: the slow near the grown ally (see LuluR.lua). NOT RETAIL: written for Amberline, after the shipped Slow buff.
-- lulu_r_slow_trigger_units.troy, which the 150 file of this buff preloads, is on the slowed unit while the slow lasts.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Slow", RequiredVarTable = "InstanceVars" } },
  { Function = BBApplyAssistMarker, Params = { Duration = 10, TargetVar = "Owner", SourceVar = "Attacker" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "lulu_r_slow_trigger_units.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN,
      SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false,
      UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Slowed", EffectIDVarTable = "InstanceVars" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Slowed", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", DeltaVar = "Slow",
      DeltaVarTable = "InstanceVars", Delta = 0 } },
}

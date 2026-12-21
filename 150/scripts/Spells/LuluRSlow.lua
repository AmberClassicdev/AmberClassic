-- Lulu, Wild Growth: the slow near the grown ally (see LuluR.lua). NOT RETAIL: written for Amberline, after the shipped Slow buff.
-- lulu_r_slow_trigger_units.troy, which the 150 file of this buff preloads, is drawn at each application and plays
-- to its end: Riot's 1.0.0.150/151 servers sent it every 0.52 s on a unit that stayed near and removed none of 436.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Slow", RequiredVarTable = "InstanceVars" } },
  { Function = BBApplyAssistMarker, Params = { Duration = 10, TargetVar = "Owner", SourceVar = "Attacker" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "lulu_r_slow_trigger_units.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN,
      SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false,
      UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Slowed" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", DeltaVar = "Slow",
      DeltaVarTable = "InstanceVars", Delta = 0 } },
}

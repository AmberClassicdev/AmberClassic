-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only: globalterrify.troy, "Terrify.dds").
-- The fear of 1.0.0.150 that runs straight away from its source (Hecarim's Onslaught of Shadows). Riot's 1.0.0.151 spectator replays put
-- GlobalTerrify.troy on every unit that got the buff (40 effects: bound to the unit, target the unit, bone "head", flags 0x20,
-- package [Shared]) and killed it when the buff ended. The unit's AI script does the running (OnFleeBegin); no casting, as the Fear script.
-- "Enemy flee speed is now higher based on how close the enemy is to Hecarim" (V1.0.0.144). No file gives the numbers. In six 1.0.0.151
-- spectator replays (40 flees) the replicated speed changes every 0.25 s with the distance to where Hecarim is then: +50 % up to about 210,
-- unchanged at about 290, stopped (a speed of 0) from about 450. The line is the best fit, 1 + (290 - distance) / 160; the fit leaves
-- 10 to 15 units of doubt on both numbers.
local NoCast = { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanCast } }
OnBuffActivateBuildingBlocks = {
  NoCast,
  { Function = BBApplyAssistMarker, Params = { Duration = 10, TargetVar = "Owner", SourceVar = "Attacker" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "GlobalTerrify.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "head", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Terror", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  NoCast,
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "OwnerPos" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Attacker", PositionVar = "SourcePos" } },
  { Function = BBDistanceBetweenPoints, Params = { Point1Var = "OwnerPos", Point2Var = "SourcePos", DestVar = "Distance" } },
  { Function = BBMath, Params = { Src1Value = 290, Src2Var = "Distance", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "SpeedMod" } },
  { Function = BBMath, Params = { Src1Var = "SpeedMod", Src1Value = 0, Src2Value = 160, MathOp = MO_DIVIDE, DestVar = "SpeedMod" } },
  { Function = BBMath, Params = { Src1Var = "SpeedMod", Src1Value = 0, Src2Value = 0.5, MathOp = MO_MIN, DestVar = "SpeedMod" } },
  { Function = BBMath, Params = { Src1Var = "SpeedMod", Src1Value = 0, Src2Value = -1, MathOp = MO_MAX, DestVar = "SpeedMod" } },
  { Function = BBIncStat, Params = { Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "SpeedMod" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanCast } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Terror", EffectIDVarTable = "InstanceVars" } },
}

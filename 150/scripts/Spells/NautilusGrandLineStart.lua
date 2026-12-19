-- Nautilus, Depth Charge: the shockwave's trail (see NautilusGrandLine.lua). NOT RETAIL: written for Amberline.
-- Hidden, on Nautilus while the wave runs: every 0.1 s Nautilus_R_sequence_impact.troy and its _02 twin burst where the wave is, along the
-- line he faced at the cast (the 150 stubs of NautilusGrandLine and NautilusGrandLineTracker preload both; RiotZed's 4.17 notes,
-- kit.nautilus.r-traffic, have every sequence impact with its twin).
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "WaveSpeed", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "WaveReach", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Start", SrcVar = "Now" } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.1, TrackTimeVar = "LastBurst", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = true }, SubBlocks = {
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Start", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Elapsed" } },
    { Function = BBMath, Params = { Src1Var = "Elapsed", Src1Value = 0, Src2Var = "WaveSpeed", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Along" } },
    { Function = BBMath, Params = { Src1Var = "Along", Src1Value = 0, Src2Var = "WaveReach", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_MIN, DestVar = "Along" } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Along", OffsetAngle = 0, PositionVar = "Burst" } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_R_sequence_impact.troy", BindObjectVar = "Nothing", PosVar = "Burst", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_R_sequence_impact_02.troy", BindObjectVar = "Nothing", PosVar = "Burst", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
}

-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only: rumble_gun_unit_impact.troy).
-- A unit burned by Flamespitter: no other spray burns it for half a second. Riot's 1.0.0.152 replays (432f7b1c, 52e0563c): the burst drawn on
-- the unit, no bone, at each burn, 0.51 to 0.53 s apart, two sprays. The buff itself was never sent to the client (Internal). It ends 0.4 s after
-- the burn on its own clock, between the two sprays, because a duration would end on the unit's own pass and could miss the second spray.
-- 1.0.0.132's record drew the burst as the spray's hit effect; the 150 record turns that off (HaveHitEffect 0).
OnBuffActivateBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Start", SecondsVarTable = "InstanceVars" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "rumble_gun_unit_impact.troy", Flags = 0,
      EffectIDVar = "Burst", TargetObjectVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src2Var = "Start", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0,
      DestVar = "Age", MathOp = MO_SUBTRACT } },
  { Function = BBIf, Params = { Src1Var = "Age", Value2 = 0.4, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
}

-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- A Spinning Axe on its way down (one buff per axe on Draven, hidden, for the 1.2 s of the flight): the landing point shows
-- draven_q_reticle.troy to everyone and draven_q_reticle_self.troy to Draven's team (both preloaded by the 150 DravenSpinningReturn file; who
-- sees which follows the RiotZed 4.17 kit's captured traffic). Riot's server never removed the two (677 each in the 1.0.0.151 replays, Draven
-- unchanged in 151): they end on the client by themselves. The catch is DravenSpinningReturn's.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "LandPos", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSetVarInTable, Params = { DestVar = "LandPos", SrcVar = "LandPos", SrcVarTable = "InstanceVars" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_reticle.troy", BindObjectVar = "Nothing", PosVar = "LandPos", TargetObjectVar = "Nothing", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "ReticleAll", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_reticle_self.troy", BindObjectVar = "Nothing", PosVar = "LandPos", TargetObjectVar = "Nothing", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Reticle", EffectIDVarTable = "InstanceVars" } },
}

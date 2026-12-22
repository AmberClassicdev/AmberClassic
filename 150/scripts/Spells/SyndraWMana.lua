-- Syndra, Force of Will: the mana an Ancient Golem gives her as she throws it (see SyndraW.lua). NOT RETAIL: written for Amberline
-- (150/scripts/README.md). The name and the effect ManaPotion_itm are the 1.0.0.150 stub's. Measured in the three throws of the replays
-- (151 3f5d: 470.4 to 481.9 in 0.5 s, 151 899c: 492.1 to 502.1 in 0.26 s, 152 5191: 63.1 to 74.8 in 0.65 s, her regeneration
-- included): 10 mana at once, whatever the rank; the effect is killed after 0.5 s. Riot never announced the buff.
OnBuffActivateBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBIncPAR, Params = { TargetVar = "Owner", Delta = 10, PARType = PAR_MANA } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "ManaPotion_itm.troy", Flags = 0, EffectIDVar = "ManaFx", EffectIDVarTable = "InstanceVars",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "ManaFx", EffectIDVarTable = "InstanceVars" } },
}

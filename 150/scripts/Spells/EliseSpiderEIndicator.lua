-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only, which names
-- elise_spider_e_enemy_indicator.troy).
-- An enemy Rappel can come down on: Riot's 1.0.0.150 servers put this buff (0.5 s, cast by Elise) on the enemies around her in the air
-- and bound Elise_spider_E_enemy_indicator.troy to each of them (replays 14aa14e8 and 97b41d48, see 150/replays).
OnBuffActivateBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spider_E_enemy_indicator.troy", BindObjectVar = "Owner", TargetObjectVar = "Nothing", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Mark", EffectIDVarTable = "InstanceVars" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Mark", EffectIDVarTable = "InstanceVars" } },
}

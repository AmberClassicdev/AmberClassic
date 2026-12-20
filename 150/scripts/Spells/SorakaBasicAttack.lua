-- Soraka's basic attack (and, by the same file under their names, SorakaBasicAttack2 and SorakaCritAttack). NOT RETAIL: written for Amberline.
-- 1.0.0.150 moved the attack's star burst out of the spell record into the script: the 1.0.0.132 records draw SorakaBasicAttack_tar as their
-- after effect (HaveAfterEffect 1, drawn by the client's attack pass), the 1.0.0.150 records switch it off (HaveAfterEffect 0, and the critical
-- strike's hit effect becomes globalhit_physical_crit) and the 1.0.0.150 stubs preload sorakabasicattack_tar.troy. The 150 script is not shipped.
-- The engine has already dealt the swing's damage (BbHookRouter.RunBasicAttackScript); the script only draws the burst on the unit hit, bound
-- to it and seen by the attacker's team through fog the way AnnieBasicAttack's (1.0.0.132) is.
-- 1.0.0.151 replays (same protocol; 151 changes only Infuse's tooltip) show Riot's server sending SorakaBasicAttack_tar on every unit hit,
-- turrets included, bound to and aimed at it (0b6d5e5d, 2027a60c). soraka_cleric_basicattack_tar.troy, also preloaded by the stub, is not in the 1.0.0.150 client's files: no skin uses it.
TargetExecuteBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "SorakaBasicAttack_tar.troy", Flags = 0, EffectIDVar = "HitFx",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
}

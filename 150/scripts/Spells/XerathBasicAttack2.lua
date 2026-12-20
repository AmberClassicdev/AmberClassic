-- Xerath's attack (XerathBasicAttack2). NOT RETAIL: written for Amberline (no 1.0.0.132 script of this name).
-- 1.0.0.150 moved the attack's burst from the record into the script: the 132 record draws xerathBasicAttack_tar as its after effect (HaveAfterEffect 1, drawn by the client's
-- attack pass), the 150 record switches it off and the stub preloads xerathbasicattack_tar.troy.
-- Riot's server sent this name on every skin: a 1.0.0.151 replay (462aa71d, same protocol, no Xerath change in the 151 notes) shows a Dark Iron
-- Xerath (skin 3, Xerath_DarkIron_MagmaDrip on him) whose attacks draw xerathBasicAttack_tar, bound to and aimed at the unit hit, never
-- xerath_DarkIron_BasicAttack_tar: the skin's burst is the client's (the stub's SpellFXOverrideSkins IronForgeXerath).
-- The engine has already dealt the swing's damage (BbHookRouter.RunBasicAttackScript); the script only draws the burst on the unit hit, bound to it, as AnnieBasicAttack (1.0.0.132) does. Reconstruction: drawn on every unit hit, as the 132 after effect was.
TargetExecuteBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "xerathBasicAttack_tar.troy", Flags = 0, EffectIDVar = "HitFx",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
}

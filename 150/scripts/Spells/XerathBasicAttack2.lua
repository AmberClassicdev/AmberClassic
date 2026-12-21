-- Xerath's attack (XerathBasicAttack2). NOT RETAIL: written for Amberline (no 1.0.0.132 script of this name).
-- 1.0.0.150 moved the attack's burst from the record into the script: the 132 record draws xerathBasicAttack_tar as its after effect (HaveAfterEffect 1, drawn by the client's
-- attack pass), the 150 record switches it off and the stub preloads xerathbasicattack_tar.troy.
-- Both stubs also preload xerath_DarkIron_BasicAttack_tar.troy and name IronForgeXerath (skin 3, Xerath_Ironforge.skn) in SpellFXOverrideSkins:
-- that skin's burst. Riot's server sends skin variants itself (1.0.0.150 replays: Jax skin 7 jax_immortal_Q_cas, Twisted Fate skin 7
-- UnderworldCardmasterStackAttack_tar; the 150 exe has no substitution table). A 1.0.0.151 replay (462aa71d) shows a skin 0 Xerath (CreateHero
-- skin id 0) drawing xerathBasicAttack_tar, bound to and aimed at the unit hit, which this script does.
-- The engine has already dealt the swing's damage (BbHookRouter.RunBasicAttackScript); the script only draws the burst on
-- the unit hit, bound to it, as AnnieBasicAttack (1.0.0.132) does. Reconstruction: drawn on every unit hit, as the 132 after effect was.
TargetExecuteBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "XerathSkinID" } },
  { Function = BBIf, Params = { Src1Var = "XerathSkinID", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "xerath_DarkIron_BasicAttack_tar.troy", BoneName = "C_BUFFBONE_GLB_CHEST_LOC", Flags = 0, EffectIDVar = "HitFx",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "xerathBasicAttack_tar.troy", BoneName = "C_BUFFBONE_GLB_CHEST_LOC", Flags = 0, EffectIDVar = "HitFx",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
}

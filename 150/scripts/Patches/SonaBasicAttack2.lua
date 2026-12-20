-- NOT RETAIL. SonaBasicAttack2 (1.0.0.132 script: Sona's attack) on 1.0.0.150. The 132 record draws SonaBasicAttack_tar as its after effect (HaveAfterEffect 1,
-- drawn by the client's attack pass); the 150 record switches it off (HaveAfterEffect 0) and the 150 stub preloads sonabasicattack_tar.troy:
-- Riot's 150 script draws it, and that script is not shipped. This patch draws it on the unit hit, before the 132 script's damage block (which
-- the engine skips on the swing's target, see BbHookRouter.RunBasicAttackScript). SonaCritAttack keeps it in its 150 record: no patch.
-- Reconstruction: drawn on every unit hit, as the 132 after effect was. GuqinSona (the stub's SpellFXOverrideSkins) has no burst of its own in the client.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBApplyDamage", Where = { TargetVar = "Target", SourceDamageType = "DAMAGESOURCE_ATTACK" },
    Before = {
      { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "SonaBasicAttack_tar.troy", Flags = 0, EffectIDVar = "HitFx",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    } },
}

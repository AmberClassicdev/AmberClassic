-- NOT RETAIL. JaxEmpowerTwo (1.0.0.132 script, Jax's Empower). Both glows of the readied weapon hang on R_hand in the 132 script; Riot's 150 server
-- named BUFFBONE_CSTM_WEAPON_1, a bone of the 150 Jax (1.0.0.150/151 replays: 446 of 446 of each).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "armsmaster_empower_self_01.troy" },
    Set = { BoneName = "BUFFBONE_CSTM_WEAPON_1", EffectIDVar = "SelfGlow" } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "armsmaster_empower_buf.troy" },
    Set = { BoneName = "BUFFBONE_CSTM_WEAPON_1" } },
  -- The 132 script keeps both glows in one variable and so removes the second only; Riot's server removed both with the buff (446 of 446 of each).
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SelfGlow", EffectIDVarTable = "InstanceVars" } },
  } },
  -- The blow's effect: the 132 script draws it twice into the variable of the weapon's glow, which the buff's end empties in the same frame,
  -- so our server took both off at once and it was never seen. Riot's 1.0.0.150/151 servers sent it once per blow and removed none of 379
  -- (the second create overwrote the first, whose number was lost): drawn once, in a variable nobody removes.
  { Global = "BuffOnHitUnitBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "EmpowerTwoHit_tar.troy" }, Count = 2, Blocks = {} },
  { Global = "BuffOnHitUnitBuildingBlocks", Function = "BBSpellBuffRemove", Where = { BuffName = "JaxEmpowerTwo" }, Before = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "EmpowerTwoHit_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", Flags = 0, EffectIDVar = "Hit150", FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
    } },
}

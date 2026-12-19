-- Varus, Hail of Arrows: one of the arrows drawn around the volley (see VarusE.lua). NOT RETAIL: written for Amberline
-- (150/scripts/README.md). It hits nothing. Where it lands the 1.0.0.150 stub names VarusEAOEMini, and VarusEAOEMini_amber, taken here
-- for Blight Crystal Varus (skin 1, the only other skin of the 1.0.0.150 character file. Choice: nothing names the skin of "_amber").
SpellOnMissileEndBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "VarusSkin" } },
  { Function = BBIf, Params = { Src1Var = "VarusSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "VarusEAOEMini_amber.troy", Flags = 0, EffectIDVar = "Fx",
        TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "VarusEAOEMini.troy", Flags = 0, EffectIDVar = "Fx",
        TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
}

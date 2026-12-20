-- NOT RETAIL. GalioIdolOfDurand, Idol of Durand (R) (1.0.0.132 script). Riot's 1.0.0.150 server sent two more effects at the start of the
-- channel, on Galio's eyes: galio_gatekeeper_ult_eyes.troy on L_eye and galio_gatekeeper_ult_eyes_02.troy on R_eye, bound to Galio, on the
-- base skin too (spectator replay 97b41d48, 29/10/2012: all 4 casts of an Order Galio, skin 0), and the release's 150 stub of this script
-- preloads both. The 132 script draws neither. They are added beside the channel effect and, a choice (the replay does not show when they
-- end), removed with it when the buff ends.
-- Gatekeeper Galio (skin 4): galio_gatekeeper_ult_unit_impact_01 on each taunted unit in place of galio_builingStatue_unit_impact_01
-- (1.0.0.151 replay with an Order Galio of skin 4: 16 of them, none of the plain one).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "galio_talion_channel.troy" }, Blocks = {
    { Function = "Matched" },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "galio_gatekeeper_ult_eyes.troy", Flags = 0, EffectIDVar = "EyeVFXLeft",
        EffectIDVarTable = "InstanceVars", BoneName = "L_eye", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false,
        FollowsGroundTilt = false, FacesTarget = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "galio_gatekeeper_ult_eyes_02.troy", Flags = 0, EffectIDVar = "EyeVFXRight",
        EffectIDVarTable = "InstanceVars", BoneName = "R_eye", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false,
        FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectRemove", Where = { EffectIDVar = "ChannelVFX" }, Blocks = {
    { Function = "Matched" },
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "EyeVFXLeft", EffectIDVarTable = "InstanceVars" } },
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "EyeVFXRight", EffectIDVarTable = "InstanceVars" } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "galio_builingStatue_unit_impact_01.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "GalioSkin150" } },
      { Function = BBIf, Params = { Src1Var = "GalioSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "galio_gatekeeper_ult_unit_impact_01.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}

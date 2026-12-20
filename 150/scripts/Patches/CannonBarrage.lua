-- NOT RETAIL. CannonBarrage (1.0.0.132 script) with Special Forces Gangplank (skin 5, a skin of 1.0.0.133-150): the 1.0.0.150 stubs preload
-- the GangPlank_SpecialForces_R_* variants and Riot's server picks them itself. Replays 1.0.0.151 14aa… and 6d… (skin 5, 13 + 254 balls):
-- the zone shows GangPlank_SpecialForces_R_Indicator_Green (Red for the other team) in place of pirate_cannonBarrage_aoe_indicator_*, with
-- GangPlank_SpecialForces_R_SpotLight at the same point in the same packet, removed when the barrage ends (6.2 s); skins 0 and 2 keep the
-- pirate_ ones (the balls: Patches/CannonBarrageBall).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "pirate_cannonBarrage_aoe_indicator_green.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "GangplankSkin150" } },
      { Function = BBIf, Params = { Src1Var = "GangplankSkin150", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "GangPlank_SpecialForces_R_Indicator_Green.troy",
            EffectNameForOtherTeam = "GangPlank_SpecialForces_R_Indicator_Red.troy" } },
        { Function = BBSpellEffectCreate, Params = { PosVar = "CastPosition", BindObjectVar = "Nothing", EffectIDVarTable = "InstanceVars",
            EffectIDVar = "SpotLight150", FacesTarget = false, FollowsGroundTilt = false, BindFlexToOwnerPAR = false, TargetObjectVar = "Target",
            EffectName = "GangPlank_SpecialForces_R_SpotLight.troy", FOWVisibilityRadius = 500, SendIfOnScreenOrDiscard = false,
            SpecificUnitOnlyVar = "Nothing", FOWTeam = TEAM_UNKNOWN, Flags = 0, PersistsThroughReconnect = false, SpecificTeamOnly = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamOfOwner", UseSpecificUnit = false } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "GangplankSkin150" } },
      { Function = BBIf, Params = { Src1Var = "GangplankSkin150", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SpotLight150", EffectIDVarTable = "InstanceVars" } },
      } },
    } },
}

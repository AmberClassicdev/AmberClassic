-- Zyra, Stranglethorns (R), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- 150 tooltip: "growing a twisted thicket at target location which deals @Effect3Amount@ (+@CharAbilityPower@) magic damage to all enemies
-- in the area as it expands. After 2 seconds, the vines snap upward knocking enemies into the air. Rampant Growth: Plants within the thicket
-- are enraged, increasing their Attack Speed by 50%."
-- How the 150 files build it: this spell (its stub preloads testcube, expirationtimer and the cast marks) and the character's ExtraSpell1
-- ZyraBrambleZoneSplash, a line spell at 650 over 1170 with a dummy missile (Zyra_Dummy_Controller.troy) and a 145 update interval. The
-- carrier starts at the centre: as it flies the thicket grows (each update reaches 145 further, up to CastRadius 500), and its end, 1.8 s
-- after the cast, snaps the vines (the tooltip's 2 seconds, counting the cast). Its stub preloads the outer ring, the hits, the spikes,
-- ZyraBrambleZoneMarker, ZyraPlantEnrage and ZyraBrambleZoneKnockUp.
-- Reconstruction: the carrier flying north and the six outer marks on a 226 ring follow the 4.14 traffic the RiotZed 4.17 kit records
-- (git.riotzed.com/RiotZed/server-public, MIT, content/kits/authored/zyra.lua); the 1 s knock-up has no 2012 source.
-- Skin: Wildfire Zyra (skin 1) gets the _hellvine marks of the same places.
SelfExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "SkinID" } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "Center" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "OwnerPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "Center" } },
  { Function = BBDistanceBetweenPoints, Params = { DestVar = "Distance", Point1Var = "OwnerPos", Point2Var = "Center" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Range", DataField = "CastRange" } },
  { Function = BBIf, Params = { Src1Var = "Distance", Src2Var = "Range", CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Range", OffsetAngle = 0,
        PositionVar = "Center" } },
  } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "BrambleCenter", SrcVar = "Center" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "BrambleLevel", SrcVar = "Level" } },
  { Function = BBSpawnMinion, Params = { Name = "k", Skin = "TestCube", AiScript = "idle.lua", PosVar = "Center",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Cube", GoldRedirectTargetVar = "Owner" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Cube", AttackerVar = "Owner", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2.5,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_R_cast_green_team.troy", EffectNameForOtherTeam = "Zyra_R_cast_red_team.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Center", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_ult_cas_target_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Center", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_ult_cas_fire_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Center", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_inner_fire_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Center", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_ult_cas_target_center.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Center", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_inner.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Center", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Cube", Distance = 226, OffsetAngle = 0, PositionVar = "Ring" } },
  { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer_fire_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Cube", Distance = 226, OffsetAngle = 60, PositionVar = "Ring" } },
  { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer_fire_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Cube", Distance = 226, OffsetAngle = 120, PositionVar = "Ring" } },
  { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer_fire_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Cube", Distance = 226, OffsetAngle = 180, PositionVar = "Ring" } },
  { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer_fire_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Cube", Distance = 226, OffsetAngle = 240, PositionVar = "Ring" } },
  { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer_fire_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Cube", Distance = 226, OffsetAngle = 300, PositionVar = "Ring" } },
  { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer_fire_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBGetSpellEffect, Params = { DestVar = "SplashRange", SpellName = "ZyraBrambleZoneSplash", DataField = "CastRange" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Cube", Distance = 0, DistanceVar = "SplashRange", OffsetAngle = 0, PositionVar = "CarrierEnd" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "CarrierEnd", EndPosVar = "CarrierEnd",
      OverrideCastPosition = true, OverrideCastPosVar = "Center", SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 0,
      OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false,
      ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
}

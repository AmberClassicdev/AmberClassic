-- Zyra, Stranglethorns: the carrier that grows the thicket and snaps its vines (see ZyraBrambleZone.lua). NOT RETAIL: written for Amberline.
-- Each update (LuaOnMissileUpdateDistanceInterval 145) the thicket reaches as far from the centre as the carrier has flown, up to
-- ZyraBrambleZone's CastRadius: an enemy it reaches for the first time takes Effect3 + Coefficient * AP magic damage (ZyraBrambleZoneMarker
-- keeps it from a second hit), and Zyra's plants it reaches are enraged (ZyraPlantEnrage, 10 s on a Thorn Spitter and 8 s on a Vine Lasher, a
-- plant's whole life). The carrier's end knocks the enemies inside into the air (ZyraBrambleZoneKnockUp, 1.5 s).
-- From Riot's server (50 casts, 1.0.0.150 to 152): the six outer marks at the first update; Zyra_Plant_Enrage twice on every plant inside at every
-- update; the ground mark under a victim with its damage and again with the knock-up; the thicket's sound at the carrier's end. Riot's names
-- "Zyra_ult_unit_ground_tar" (no extension) and "zyra_r_outer_sound.troy" (the client's file is Zyra_r_outer_sound.troy.troybin) match no file of
-- the client, so the two never showed; they are sent here under the client's names (project owner's choice for spelling mistakes).
SpellOnMissileUpdateBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "SkinID" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Center", SrcVar = "BrambleCenter", SrcVarTable = "CharVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", SrcVar = "BrambleLevel", SrcVarTable = "CharVars" } },
  { Function = BBIf, Params = { Src1Var = "BrambleRing", Src1VarTable = "CharVars", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "BrambleRing", SrcValue = true } },
    { Function = BBSetVarInTable, Params = { DestVar = "Cube", SrcVar = "BrambleCube", SrcVarTable = "CharVars" } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Cube", Distance = 226, OffsetAngle = 0, PositionVar = "Ring" } },
    { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer_fire_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Cube", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer.troy", BindObjectVar = "Nothing", TargetObjectVar = "Cube", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Cube", Distance = 226, OffsetAngle = 60, PositionVar = "Ring" } },
    { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer_fire_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Cube", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer.troy", BindObjectVar = "Nothing", TargetObjectVar = "Cube", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Cube", Distance = 226, OffsetAngle = 120, PositionVar = "Ring" } },
    { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer_fire_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Cube", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer.troy", BindObjectVar = "Nothing", TargetObjectVar = "Cube", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Cube", Distance = 226, OffsetAngle = 180, PositionVar = "Ring" } },
    { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer_fire_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Cube", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer.troy", BindObjectVar = "Nothing", TargetObjectVar = "Cube", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Cube", Distance = 226, OffsetAngle = 240, PositionVar = "Ring" } },
    { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer_fire_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Cube", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer.troy", BindObjectVar = "Nothing", TargetObjectVar = "Cube", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Cube", Distance = 226, OffsetAngle = 300, PositionVar = "Ring" } },
    { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer_fire_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Cube", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer.troy", BindObjectVar = "Nothing", TargetObjectVar = "Cube", PosVar = "Ring", OrientTowardsVar = "Cube", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    } },
  } },
  { Function = BBDistanceBetweenPoints, Params = { DestVar = "Radius", Point1Var = "Center", Point2Var = "MissilePosition" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "MaxRadius", SpellName = "ZyraBrambleZone", DataField = "CastRadius" } },
  { Function = BBMath, Params = { Src1Var = "Radius", Src1Value = 0, Src2Var = "MaxRadius", Src2Value = 0, MathOp = MO_MIN, DestVar = "Radius" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "ZyraBrambleZone", Effect = 3, LevelVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "ZyraBrambleZone", DataField = "Coefficient" } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Center", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Unit", CasterVar = "Owner", BuffName = "ZyraBrambleZoneMarker" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "ZyraBrambleZoneMarker",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2.5,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
      { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
      { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
          DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
          SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_unit_impact_fire_hellvine.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_ult_unit_ground_tar_hellvine.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "", Flags = 0,
            FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
            SpecificUnitOnlyVar = "Nothing", SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_unit_impact.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_ult_unit_ground_tar.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "", Flags = 0,
            FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
            SpecificUnitOnlyVar = "Nothing", SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
      } },
    } },
  } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Center", Range = 0, RangeVar = "Radius",
      Flags = "AffectFriends AffectMinions ", IteratorVar = "Plant", BuffNameFilter = "ZyraThorn", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_Plant_Enrage.troy", BindObjectVar = "Plant", TargetObjectVar = "Plant", BoneName = "Vine_5", Flags = 0,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        SpecificUnitOnlyVar = "Nothing", SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_Plant_Enrage.troy", BindObjectVar = "Plant", TargetObjectVar = "Plant", BoneName = "Vine_5", Flags = 0,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        SpecificUnitOnlyVar = "Nothing", SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Plant", CasterVar = "Owner", BuffName = "ZyraPlantEnrage" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Plant", AttackerVar = "Owner", BuffName = "ZyraPlantEnrage",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1,
          Duration = 10, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
  } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Center", Range = 0, RangeVar = "Radius",
      Flags = "AffectFriends AffectMinions ", IteratorVar = "Plant", BuffNameFilter = "ZyraGraspingPlant", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_Plant_Enrage.troy", BindObjectVar = "Plant", TargetObjectVar = "Plant", BoneName = "Vine_5", Flags = 0,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        SpecificUnitOnlyVar = "Nothing", SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_Plant_Enrage.troy", BindObjectVar = "Plant", TargetObjectVar = "Plant", BoneName = "Vine_5", Flags = 0,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        SpecificUnitOnlyVar = "Nothing", SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Plant", CasterVar = "Owner", BuffName = "ZyraPlantEnrage" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Plant", AttackerVar = "Owner", BuffName = "ZyraPlantEnrage",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1,
          Duration = 8, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
  } },
}
SpellOnMissileEndBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "SkinID" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Center", SrcVar = "BrambleCenter", SrcVarTable = "CharVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Cube", SrcVar = "BrambleCube", SrcVarTable = "CharVars" } },
  { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer_sound_hellvine.troy.troy", BindObjectVar = "Cube", TargetObjectVar = "Cube", BoneName = "", Flags = 0,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        SpecificUnitOnlyVar = "Nothing", SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_outer_sound.troy.troy", BindObjectVar = "Cube", TargetObjectVar = "Cube", BoneName = "", Flags = 0,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        SpecificUnitOnlyVar = "Nothing", SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Radius", SpellName = "ZyraBrambleZone", DataField = "CastRadius" } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Center", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_unit_impact_spike_hellvine.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_ult_unit_ground_tar_hellvine.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_unit_impact_spike.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_ult_unit_ground_tar.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "", Flags = 0,
            FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
            SpecificUnitOnlyVar = "Nothing", SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
      } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "ZyraBrambleZoneKnockUp",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 1.5,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = true, IsHiddenOnClient = false } },
    } },
  } },
}

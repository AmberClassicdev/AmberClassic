-- Zyra, Stranglethorns: the carrier that grows the thicket and snaps its vines (see ZyraBrambleZone.lua). NOT RETAIL: written for Amberline.
-- Each update (LuaOnMissileUpdateDistanceInterval 145) the thicket reaches as far from the centre as the carrier has flown, up to
-- ZyraBrambleZone's CastRadius: an enemy it reaches for the first time takes Effect3 + Coefficient * AP magic damage (ZyraBrambleZoneMarker
-- keeps it from a second hit), and Zyra's plants it reaches are enraged for the rest of their lives (the RiotZed 4.17 kit's reading).
-- The carrier's end knocks the enemies inside into the air (ZyraBrambleZoneKnockUp, 1 s).
SpellOnMissileUpdateBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "SkinID" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Center", SrcVar = "BrambleCenter", SrcVarTable = "CharVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", SrcVar = "BrambleLevel", SrcVarTable = "CharVars" } },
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
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_r_unit_impact.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      } },
    } },
  } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Center", Range = 0, RangeVar = "Radius",
      Flags = "AffectFriends AffectMinions ", IteratorVar = "Plant", BuffNameFilter = "ZyraThorn", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Plant", CasterVar = "Owner", BuffName = "ZyraPlantEnrage" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Plant", AttackerVar = "Owner", BuffName = "ZyraPlantEnrage",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1,
          Duration = 30, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
  } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Center", Range = 0, RangeVar = "Radius",
      Flags = "AffectFriends AffectMinions ", IteratorVar = "Plant", BuffNameFilter = "ZyraGraspingPlant", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Plant", CasterVar = "Owner", BuffName = "ZyraPlantEnrage" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Plant", AttackerVar = "Owner", BuffName = "ZyraPlantEnrage",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1,
          Duration = 30, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
  } },
}
SpellOnMissileEndBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "SkinID" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Center", SrcVar = "BrambleCenter", SrcVarTable = "CharVars" } },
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
      } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "ZyraBrambleZoneKnockUp",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 1,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
  } },
}

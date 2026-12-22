-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Lunar Rush's dash (see DianaTeleport); the target is the buff's caster. The dash ends with diana_r_end.troy on Diana (preloaded by
-- the 150 DianaTeleport script); the hit and the refresh effects have _valkyrie names for skin 1. Shapes as Riot's 150 server sent them
-- (NA spectator replay 97b41d48, 6 dashes): diana_r_tar unbound at the target's point (no bind, no target), diana_r_end on Diana.
-- diana_r_cas (made by DianaTeleport on Diana) is killed on arrival, just before those two (0x37 in the replay), so its glow does not stay.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "TargetPos", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Distance", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "DashSpeed", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Damage", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { Status = SetGhosted, TargetVar = "Owner", SrcValue = true } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "TargetPos", TargetVarTable = "InstanceVars", Speed = 0, SpeedVar = "DashSpeed", SpeedVarTable = "InstanceVars", Gravity = 0, IdealDistance = 0, IdealDistanceVar = "Distance", IdealDistanceVarTable = "InstanceVars", MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "CastFx", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { Status = SetGhosted, TargetVar = "Owner", SrcValue = false } },
}
BuffOnMoveEndBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "CastFx", EffectIDVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "diana_r_end.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
  { Function = BBSpellBuffClear, Params = { TargetVar = "Owner", BuffName = "DianaTeleportMarker" } },
}
BuffOnMoveSuccessBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Caster" } },
  { Function = BBBreakSpellShields, Params = { TargetVar = "Caster" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "DianaSkin" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Caster", PositionVar = "HitPos" } },
  { Function = BBIf, Params = { Src1Var = "DianaSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "diana_r_tar_valkyrie.troy", BindObjectVar = "Nothing", PosVar = "HitPos", TargetObjectVar = "Nothing", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "diana_r_tar.troy", BindObjectVar = "Nothing", PosVar = "HitPos", TargetObjectVar = "Nothing", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
  } },
  { Function = BBApplyDamage, Params = { TargetVar = "Caster", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "Damage", DamageVarTable = "InstanceVars", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBIfHasBuff, Params = { OwnerVar = "Caster", BuffName = "DianaMoonlight", AttackerVar = "Owner" }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "DianaSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_r_teleport_success_valkyrie.troy", BindObjectVar = "Nothing", PosVar = "HitPos", TargetObjectVar = "Nothing", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_r_teleport_success.troy", BindObjectVar = "Nothing", PosVar = "HitPos", TargetObjectVar = "Nothing", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
    } },
    -- Riot's server set the cooldown to 0.5 s on arrival, not 0 (RiotZed 4.17 captures, kit.diana.r-traffic: 11 resets of 11).
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 3, Src = 0.5, BroadcastEvent = false } },
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 25000, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "DianaMoonlight", ResetDuration = 0 } },
    } },
  } },
}

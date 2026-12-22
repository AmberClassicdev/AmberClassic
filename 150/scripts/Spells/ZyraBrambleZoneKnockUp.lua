-- Zyra, Stranglethorns: airborne (see ZyraBrambleZone.lua), after the shipped Pulverize: a hop in place, no move, attack or cast.
-- Global_Stun over the head for as long, as Riot's server sends it. NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBGetRandomPointInAreaUnit, Params = { TargetVar = "Owner", Radius = 10, InnerRadius = 10, ResultVar = "BouncePos" } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "BouncePos", Speed = 10, Gravity = 20, MoveBackBy = 0,
      MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION,
      IdealDistance = 10 } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanCast } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Global_Stun.troy", BindObjectVar = "Owner", TargetObjectVar = "Nothing", BoneName = "C_BUFFBONE_GLB_HEAD_LOC", EffectIDVar = "StunFx", EffectIDVarTable = "InstanceVars", Flags = 0,
      FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      SpecificUnitOnlyVar = "Nothing", SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBApplyAssistMarker, Params = { Duration = 10, TargetVar = "Owner", SourceVar = "Attacker" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanCast } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "StunFx", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanCast } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanMove } },
}

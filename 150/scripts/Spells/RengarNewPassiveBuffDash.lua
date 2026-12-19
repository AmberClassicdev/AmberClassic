-- Rengar, Unseen Predator: the leap (see RengarNewPassive.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The 1.0.0.150 stub of this name preloads Rengar_LeapStart, Rengar_LeapSound and Rengar_LeapEnd; the leap clip of his model is Spell5.
BuffName = nil
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Landing", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Rengar_LeapStart.troy", Flags = 0, EffectIDVar = "StartFx",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
      FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Rengar_LeapSound.troy", Flags = 0, EffectIDVar = "SoundFx",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
      FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell5", TargetVar = "Owner", ScaleTime = 0, Loop = false, Blend = false, Lock = false } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "Landing", TargetVarTable = "InstanceVars", Speed = 1500, Gravity = 10,
      MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = POSTPONE_CURRENT_ORDER,
      MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 600 } },
}
BuffOnMoveEndBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Rengar_LeapEnd.troy", Flags = 0, EffectIDVar = "EndFx",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
      FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
}

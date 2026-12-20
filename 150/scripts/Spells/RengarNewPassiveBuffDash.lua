-- Rengar, Unseen Predator: the leap (see RengarNewPassive.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The 1.0.0.150 stub of this name preloads Rengar_LeapStart, Rengar_LeapSound and Rengar_LeapEnd; the leap clip of his model is Spell5.
BuffName = nil
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Landing", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  -- Riot's server (1.0.0.151 replays, 137 leaps): Spell5, then Rengar_LeapSound on him in the same frame, Rengar_LeapStart (grass
  -- thrown up) beside it only on a leap out of the brush (77 of 137; none from the stealth of Thrill of the Hunt).
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell5", TargetVar = "Owner", ScaleTime = 0, Loop = false, Blend = false, Lock = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Rengar_LeapSound.troy", Flags = 0, EffectIDVar = "SoundFx",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
      FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBIf, Params = { Src1Var = "FromBrush", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Rengar_LeapStart.troy", Flags = 0, EffectIDVar = "StartFx",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
        FollowsGroundTilt = false, FacesTarget = false } },
  } },
  -- The arc: Riot's 4.17 server sent this leap as a forced path whose speed and gravity went by its length (RiotZed kit.rengar.leap-traffic:
  -- gravity 75 near 350 units down to 50 at 800, speeds 1410-1880; the bands are the means its kit takes). No 2012 source gives them; they
  -- replace a fixed 1500 with IdealDistance 600, which made every leap last 0.4 s and look floaty. IdealDistance 0: the speed is the speed.
  { Function = BBSetVarInTable, Params = { DestVar = "LandingPos", SrcVar = "Landing", SrcVarTable = "InstanceVars" } },
  { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "LandingPos", DestVar = "Length" } },
  { Function = BBIf, Params = { Src1Var = "Length", Value2 = 400, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "Landing", TargetVarTable = "InstanceVars", Speed = 1600, Gravity = 75,
        MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = POSTPONE_CURRENT_ORDER,
        MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 0 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Length", Value2 = 500, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "Landing", TargetVarTable = "InstanceVars", Speed = 1500, Gravity = 65,
        MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = POSTPONE_CURRENT_ORDER,
        MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 0 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Length", Value2 = 600, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "Landing", TargetVarTable = "InstanceVars", Speed = 1470, Gravity = 60,
        MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = POSTPONE_CURRENT_ORDER,
        MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 0 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Length", Value2 = 750, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "Landing", TargetVarTable = "InstanceVars", Speed = 1675, Gravity = 55,
        MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = POSTPONE_CURRENT_ORDER,
        MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 0 } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "Landing", TargetVarTable = "InstanceVars", Speed = 1880, Gravity = 50,
        MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = POSTPONE_CURRENT_ORDER,
        MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 0 } },
  } },
}
-- The landing, as Riot's server (1.0.0.151 replays, 124 landings): Rengar_LeapEnd on the ground where he lands, bound to nothing, and
-- BloodSlash.troy on the leap's target (123 of 124; the 1.0.0.150 stub preloads bloodslash).
BuffOnMoveEndBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Here" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Here", EffectName = "Rengar_LeapEnd.troy", Flags = 0, EffectIDVar = "EndFx",
      TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
      FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "Prey", SrcVar = "Prey", SrcVarTable = "InstanceVars" } },
  { Function = BBIf, Params = { Src1Var = "Prey", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Prey", EffectName = "BloodSlash.troy", Flags = 0, EffectIDVar = "SlashFx",
        TargetObjectVar = "Prey", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
        FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
}

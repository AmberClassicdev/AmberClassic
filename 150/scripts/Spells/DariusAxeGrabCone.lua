-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Apprehend: Darius pulls every enemy in a 25 degree half-angle cone (CastConeAngle) up to 550 (CastRange) in front of him towards
-- himself. A pulled unit cannot move, attack or cast while it flies (1800 units/s, as Rocket Grab's pull) and is released when it lands.
-- The pulled unit's buff is this script (BuffName "Stun" in the 150 record), 1 s at most: the duration Riot's 150/151 servers put in its BuffAdd2
-- (222 of 251; the rest shorter, tenacity).
-- The pull ends 50 units from Darius at 1800 with gravity 5 (Riot's 1.0.0.150/151 servers, 276 pulls: start 0.32-0.41 s after the cast
-- answer, end 48-52 units from Darius's centre). The record's MissileSpeed (1500) is not the pull: the spell launches no missile.
-- The bump: 0.05 s after landing, Riot sends a second dash of the same unit straight away from Darius, keeping its facing
-- (165 of 175 pulled champions, 110 of 113 other units): a champion hops 30 units in 0.375 s with gravity 21, any other unit 120 in
-- 0.5 s with gravity 15. The buff (the stun) leaves when the bump lands (median 0.05 s after). Riot's bump is longer when units crowd
-- (champions up to ~120, minions up to ~290); that spreading is not reproduced: each unit takes the lone distance (choice, no rule found).
SelfExecuteBuildingBlocks = {
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 575, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
    { Function = BBGetOffsetAngle, Params = { UnitVar = "Owner", OffsetPointVar = "Unit", OutputAngleVar = "Angle" } },
    { Function = BBIf, Params = { Src1Var = "Angle", Value2 = 25, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Angle", Value2 = -25, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
          { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_e_tar.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_e_tar_02.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "chest", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_e_tar_unit_trail.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "C_BuffBone_Glb_Center_Loc", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "DariusAxeGrabCone", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Stun, Duration = 1, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
        } },
      } },
    } },
  } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBGetUnitPosition, Params = { UnitVar = "Attacker", PositionVar = "LandPos" } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanCast, TargetVar = "Owner", SrcValue = false } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "LandPos", Speed = 1800, Gravity = 5, IdealDistance = 0, MoveBackBy = 50, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION } },
}
-- The bump flash goes with the hop: Riot's server took it down 0.3 to 0.6 s after making it (270 of 271, 1.0.0.150/151 replays).
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Bump", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanCast, TargetVar = "Owner", SrcValue = true } },
}
-- The pulled unit lands: darius_axegrab_collision.troy (preloaded by the 1.0.0.150 stub: a flash with the DariusAxeGrabConeBump sound).
-- Choice: the stub does not say when it plays; the bump of a pulled unit is its landing at Darius's feet.
-- First move end = the pull: play the bump flash and hop away from Darius. Second move end = the hop: release the unit.
BuffOnMoveEndBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Bumped", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Bumped", DestVarTable = "InstanceVars", SrcValue = true } },
    { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "darius_axegrab_collision.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner",
          BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true,
          FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner",
          EffectIDVar = "Bump", EffectIDVarTable = "InstanceVars" } },
      -- Distance + the distance of the two centres: the hop is the literal distance (BBMoveAway counts from the centre of AwayFrom).
      { Function = BBGetUnitPosition, Params = { UnitVar = "Attacker", PositionVar = "AwayPos" } },
      { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "AwayPos", DestVar = "Centre" } },
      { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
        { Function = BBMoveAway, Params = { UnitVar = "Owner", AwayFromVar = "Attacker", Distance = 30, DistanceVar = "Centre", Speed = 80, Gravity = 21, IdealDistance = 0, DistanceInner = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = KEEP_CURRENT_FACING } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBMoveAway, Params = { UnitVar = "Owner", AwayFromVar = "Attacker", Distance = 120, DistanceVar = "Centre", Speed = 240, Gravity = 15, IdealDistance = 0, DistanceInner = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = KEEP_CURRENT_FACING } },
      } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
  } },
}

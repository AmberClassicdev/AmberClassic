-- Lulu, Wild Growth: airborne (see LuluR.lua): thrown away from the grown ally, no move, attack or cast.
-- NOT RETAIL: written for Amberline. The flight is the one Riot's 1.0.0.150/151 servers sent (33 knock-ups after a Wild Growth cast in
-- the replays, WaypointGroupWithSpeed 0x61): gravity 32, 0.70 s in the air (30 of 33 between 0.69 and 0.72 s; shorter when a wall cuts
-- the way), away from the ally (InstanceVars.Center, the ally's place when the growth lifts). A unit near the ally lands about 275 from
-- it (7 units starting 12 to 156 away land 273 to 296 away; 2 others starting 14 away land 176 and 190 away); one farther away
-- flies 95 to 121 units (17 units starting 205 to 467 away; the length goes down as the unit's body gets larger, 110 is about the
-- median and the rule behind it is not known; 5 more fly 46 to 89). Distances are from the cast's target point. The stun
-- itself lasts 0.5 s (LuluR.lua; Riot's buff of type Stun, 0.5 s on 19 of 33), shorter than the flight. Before: a hop in place at
-- speed 20, modelled on the shipped Pulverize.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Center", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Center", SrcVar = "Center", SrcVarTable = "InstanceVars" } },
  { Function = BBDistanceBetweenObjectAndPoint, Params = { DestVar = "From", ObjectVar = "Owner", PointVar = "Center" } },
  { Function = BBMath, Params = { Src1Var = "From", Src1Value = 0, Src2Value = 110, DestVar = "LandAt", MathOp = MO_ADD } },
  { Function = BBMath, Params = { Src1Var = "LandAt", Src1Value = 0, Src2Value = 275, DestVar = "LandAt", MathOp = MO_MAX } },
  { Function = BBMath, Params = { Src1Var = "LandAt", Src2Var = "From", Src1Value = 0, Src2Value = 0, DestVar = "Flight", MathOp = MO_SUBTRACT } },
  { Function = BBMath, Params = { Src1Var = "Flight", Src1Value = 0, Src2Value = 0.7, DestVar = "FlightSpeed", MathOp = MO_DIVIDE } },
  { Function = BBMoveAway, Params = { UnitVar = "Owner", AwayFromVar = "Center", Speed = 0, SpeedVar = "FlightSpeed", Gravity = 32, Distance = 0,
      DistanceVar = "LandAt", DistanceInner = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER,
      IdealDistance = 0 } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanCast } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
  { Function = BBApplyAssistMarker, Params = { Duration = 10, TargetVar = "Owner", SourceVar = "Attacker" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanCast } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanCast } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanMove } },
}

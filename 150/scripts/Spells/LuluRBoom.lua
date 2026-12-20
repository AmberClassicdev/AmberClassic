-- Lulu, Wild Growth: airborne (see LuluR.lua), after the shipped Pulverize: a hop in place, no move, attack or cast.
-- NOT RETAIL: written for Amberline. The shipped 1.0.0.132 Pulverize hops 10 units at speed 10 with gravity 20 (1 s in the air for its 1 s
-- stun); LuluRBoom lasts 0.5 s (LuluR.lua), so the same hop is flown at speed 20 and lands when the knock-up ends instead of 0.5 s later.
OnBuffActivateBuildingBlocks = {
  { Function = BBGetRandomPointInAreaUnit, Params = { TargetVar = "Owner", Radius = 10, InnerRadius = 10, ResultVar = "BouncePos" } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "BouncePos", Speed = 20, Gravity = 20, MoveBackBy = 0,
      MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION,
      IdealDistance = 10 } },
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

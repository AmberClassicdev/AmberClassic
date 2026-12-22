-- Nautilus, Depth Charge: airborne (see NautilusGrandLine.lua): thrown in a random direction, no move, attack or cast. The throw is the 0x61 of
-- Riot's 1.0.0.151 and 152 replays 079770ba and 432f12ba: 75 to 78 units at 79 to 82 with gravity 25 (19 of 21 of those sent).
-- NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBGetRandomPointInAreaUnit, Params = { TargetVar = "Owner", Radius = 75, InnerRadius = 75, ResultVar = "BouncePos" } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "BouncePos", Speed = 80, Gravity = 25, MoveBackBy = 0,
      MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = KEEP_CURRENT_FACING,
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

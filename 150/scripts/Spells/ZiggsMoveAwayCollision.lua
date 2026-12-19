-- Ziggs, Satchel Charge: Ziggs's own flight away from the blast (see ZiggsW.lua). NOT RETAIL: written for Amberline.
-- Like the shipped MoveAwayCollision (the buff the release's stub names MoveAway too), without the assist marker: Ziggs flies over walls to
-- the farthest point within the distance (Reconstruction, RiotZed kit.ziggs.w-self-knock-walls), and cannot act in the air.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Distance", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Speed", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Gravity", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Center", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Center", SrcVar = "Center", SrcVarTable = "InstanceVars" } },
  { Function = BBMoveAway, Params = { UnitVar = "Owner", AwayFromVar = "Center", Speed = 0, Gravity = 0, Distance = 0,
      DistanceVar = "Distance", DistanceVarTable = "InstanceVars", SpeedVar = "Speed", SpeedVarTable = "InstanceVars",
      GravityVar = "Gravity", GravityVarTable = "InstanceVars", DistanceInner = 0, MovementType = FURTHEST_WITHIN_RANGE,
      MovementOrdersType = CANCEL_ORDER, IdealDistance = 0, IdealDistanceVar = "IdealDistance", IdealDistanceVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanCast } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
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

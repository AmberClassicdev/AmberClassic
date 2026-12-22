-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- The mark of a unit struck by Devastating Charge's attack: a hidden Stun of 0.01 s, as Riot's server sent it (see HecarimRampAttack).
-- The knockback goes with it: in Riot's 1.0.0.151 traffic a unit that refuses the mark (Dragon, Olaf in Ragnarok) is not pushed either.
-- Pushed 258 to 262 units straight away from Hecarim in 0.31 s (827 to 835 a second).
OnBuffActivateBuildingBlocks = {
  { Function = BBGetUnitPosition, Params = { UnitVar = "Attacker", PositionVar = "AwayPos" } },
  { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "AwayPos", DestVar = "Centre" } },
  { Function = BBMath, Params = { Src1Var = "Centre", Src1Value = 0, Src2Value = 260, MathOp = MO_ADD, DestVar = "Goal" } },
  { Function = BBMoveAway, Params = { UnitVar = "Owner", AwayFromVar = "Attacker", Distance = 0, DistanceVar = "Goal", Speed = 840, Gravity = 0, IdealDistance = 0, DistanceInner = 0, MovementType = FIRST_WALL_HIT, MovementOrdersType = POSTPONE_CURRENT_ORDER, MovementOrdersFacing = KEEP_CURRENT_FACING } },
}

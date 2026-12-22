-- NOT RETAIL. Pantheon_LeapBash, Aegis of Zeonia (W) (1.0.0.132 script, the same speed and gravity table in Riot's later traffic).
-- No Pantheon in the 150/151 replays. Riot's 1.0.0.152 server, 73 leaps (WaypointGroupWithSpeed 0x61 after the 0xB2; 152 did not change the
-- spell), read with the target's position at the cast:
-- * the speed and gravity band is the one of the gap between the two bodies, as the script says: gravity 80 (gap 375 or more) from a centre
--   distance of 502, 100 (275) from 408, 120 (175) from 296, with 65 + 65 of radii.
-- * the leap stops 40 short of contact: 168 to 173 from the centre of a target that did not move, 185 for Volibear (80 + 65). 8 of the 73
--   leaps go on to the centre itself; no cause found, not reproduced.
-- * the leap lasts 0.91 x gap / the band's speed (73 of 73 within 7 units of that line), whatever its length: 581 for 62 units, 1005 for 430.
-- The leap this patch had before took the band of the centre distance and stopped at contact at the band's own speed.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBMove", Where = { IdealDistanceVar = "Distance" },
    Set = { IdealDistanceVar = "LeapIdeal", MoveBackByVar = "LeapBack" }, Before = {
    { Function = BBGetUnitPosition, Params = { UnitVar = "Attacker", PositionVar = "LeapFrom" } },
    { Function = BBDistanceBetweenPoints, Params = { Point1Var = "LeapFrom", Point2Var = "targetPos", DestVar = "LeapCentre" } },
    { Function = BBMath, Params = { Src1Var = "LeapCentre", Src2Var = "Distance", Src1Value = 0, Src2Value = 0, DestVar = "LeapBack", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "LeapBack", Src1Value = 0, Src2Value = 40, DestVar = "LeapBack", MathOp = MO_ADD } },
    { Function = BBMath, Params = { Src1Var = "Distance", Src1Value = 0, Src2Value = 0.91, DestVar = "LeapIdeal", MathOp = MO_MULTIPLY } },
  } },
}

-- NOT RETAIL. Pantheon_LeapBash, Aegis of Zeonia (W) (1.0.0.132 script, the same speed and gravity table in Riot's later traffic).
-- The script picks the leap's speed and gravity by "Distance" (BBDistanceBetweenObjects Target-Attacker) and leaps that far toward
-- the target's centre. Our BBDistanceBetweenObjects is the gap between the two bodies (BbSpellHost.DistanceBetweenObjects), so the
-- leap took the band of a shorter leap and flew past the gap to the target's centre at a speed raised to match.
-- Riot's 1.0.0.152 server (53 Aegis leaps in 4 replays, WaypointGroupWithSpeed 0x61; no Pantheon in the 150/151 replays, and 152 did not
-- change the spell): the band follows the centre distance (gravity 80 from a leap of about 280, i.e. a centre distance of 375 less
-- both bodies), the leap stops where the bodies touch, at the band's speed (80: 984 to 1010 for 1000). So: the band by the centre
-- distance, the leap by the gap.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBDistanceBetweenObjects", Where = { DestVar = "Distance" }, Blocks = {
    { Function = BBGetUnitPosition, Params = { UnitVar = "Attacker", PositionVar = "LeapFrom" } },
    { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "LeapTo" } },
    { Function = BBDistanceBetweenPoints, Params = { Point1Var = "LeapFrom", Point2Var = "LeapTo", DestVar = "Distance" } },
    { Function = BBDistanceBetweenObjects, Params = { ObjectVar1 = "Attacker", ObjectVar2 = "Target", DestVar = "LeapGap" } },
    { Function = BBMath, Params = { Src1Var = "Distance", Src2Var = "LeapGap", Src1Value = 0, Src2Value = 0, DestVar = "LeapBack", MathOp = MO_SUBTRACT } },
  } },
  -- No ideal distance (it would stretch the band's speed over the trip, BbNativeHandlers.IdealSpeed): the leap stops the two bodies short of
  -- the centre at the band's own speed.
  { Global = "TargetExecuteBuildingBlocks", Function = "BBMove", Where = { IdealDistanceVar = "Distance" }, Remove = { "IdealDistanceVar" },
    Set = { MoveBackByVar = "LeapBack" } },
}

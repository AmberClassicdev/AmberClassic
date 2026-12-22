-- NOT RETAIL. RivenKnockback, the push of Broken Wings' third strike (1.0.0.132 script). Riot's 1.0.0.151/152 servers (0x61 after the
-- third cast, patches 151 and 152 did not touch Riven) push every unit 174 to 176 units in 0.5 s, gravity 10, whatever its radius (champions
-- of 65 and 80, minions) and its distance. So the push counts from the distance of the two centres: 175 more than it, not 225 more than the
-- gap between the bodies, which gives 95 on a champion and 112 on a minion.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBDistanceBetweenObjects", Where = { DestVar = "Dist" }, Count = 1, Blocks = {
    { Function = BBGetUnitPosition, Params = { UnitVar = "Attacker", PositionVar = "AwayPos" } },
    { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "AwayPos", DestVar = "Dist" } },
  } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBMath", Where = { DestVar = "Dist", Src1Value = 225 }, Count = 1, Set = { Src1Value = 175 } },
}

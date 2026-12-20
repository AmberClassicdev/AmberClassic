-- NOT RETAIL. UFSlash, Unstoppable Force (R) (1.0.0.132 script) with the 1.0.0.150 charge speed. The 132 script charges at its movement speed + 1000;
-- Riot's 150 server charged at about 1900 (10 charges in the 1.0.0.150 replays, WaypointGroupWithSpeed 0x61: 1804 to 1904, 1888 for 6 of them;
-- 1.0.0.151: 1860 to 1946), which is movement speed + 1500 for a Malphite running at 300 to 400. Before (20 December 2026) a charge took about
-- 1.5 times as long as Riot's. Choice without a patch note: the 1500 (the later wiki's "1500 + movement speed"), the spread fitting a speed-bound term.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBMath", Where = { DestVar = "SlashSpeed", Src1Var = "MoveSpeed" }, Set = { Src2Value = 1500 } },
}

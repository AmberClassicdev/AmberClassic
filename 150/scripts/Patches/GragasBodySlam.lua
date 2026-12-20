-- NOT RETAIL. GragasBodySlam, Body Slam (E) (1.0.0.132 script) with the 1.0.0.150 dash speed. The 132 script writes its own speeds (650/750/800/950/1050);
-- 1.0.0.142 made it 1050 at every rank and 1.0.0.146 lowered it to 900 (patch notes, riftpatchnotes.com and the wiki's V1.0.0.146 page). Riot's
-- 1.0.0.151 server sent 900 at every rank (55 Body Slams in the replays of 151, WaypointGroupWithSpeed 0x61: 895 to 905, a few shorter ones
-- cut by walls), while Effect3 of the player's 150 spell data still reads 850/900/950/1000/1050. Before (20 December 2026) this patch read Effect3.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "DashSpeed", DestVarTable = "NextBuffVars" },
    Block = { Function = BBSetVarInTable, Params = { DestVar = "DashSpeed", DestVarTable = "NextBuffVars", SrcValue = 900 } } },
}

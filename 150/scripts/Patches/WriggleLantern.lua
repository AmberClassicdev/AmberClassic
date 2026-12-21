-- NOT RETAIL. WriggleLantern, the active of Wriggle's Lantern (3154, 1.0.0.132 script): it spawns its ward as character WriggleLantern, a record
-- the 1.0.0.150 client no longer ships (Data/Characters holds SightWard and VisionWard only), so the spawn failed and no ward was placed.
-- Riot's server keeps the unit's name and gives it the Sight Ward's character: every Wriggle ward of the 1.0.0.150 and 1.0.0.151 replays is a
-- SpawnMinion (0x7A) with name WriggleLantern and skin SightWard.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpawnMinion", Where = { Skin = "WriggleLantern" }, Set = { Skin = "SightWard" } },
}

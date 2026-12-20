-- NOT RETAIL. CaitlynYordleTrap, Yordle Snap Trap (W) (1.0.0.132 script) with the trap as Riot's 1.0.0.150 server spawned it.
-- 1.0.0.141 notes: "Yordle Snap Trap now properly ignores unit collision when placed." The 132 call passes IgnoreCollision false; Riot's
-- SpawnMinion (0x7A) of CaitlynTrap carries the ignore-collision bit (bit 9 of the u16 @0x1E) in 222 of 225 spawns of the 1.0.0.150/151
-- replays. Its name (@0x28) is "Cupcake Trap" in all 225 (the 132 script names it "Noxious Trap", Teemo's name).
-- Reconstruction: the 150 script is not shipped; the two values are read from Riot's traffic.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpawnMinion", Where = { Skin = "CaitlynTrap" }, Set = { IgnoreCollision = true, Name = "Cupcake Trap" } },
}

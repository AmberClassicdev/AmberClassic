-- NOT RETAIL. CharScriptTwitch (1.0.0.132 script: Deadly Venom). Riot's BuffAdd2 of DeadlyVenom carries 6.0 s (150/151 replays, 1 192 adds;
-- the 150 tooltip says "over 6 seconds"), where the 1.0.0.132 script adds it for 6.1 s.
Patches = {
  { Global = "CharOnHitUnitBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "DeadlyVenom" }, Set = { Duration = 6 } },
}

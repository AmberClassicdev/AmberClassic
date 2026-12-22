-- NOT RETAIL. Meditate (W) (1.0.0.132 script) adds its buff for 4.9 s; Riot's 1.0.0.150 to 152 servers announced 5 s (46 of 50 adds, 5 of 6 in the
-- 1.0.0.150 replay 5f6e5c45, the others seen in progress), the length of the channel.
Patches = {
  { Global = "ChannelingStartBuildingBlocks", Function = "BBSpellBuffAdd", Set = { Duration = 5 } },
}

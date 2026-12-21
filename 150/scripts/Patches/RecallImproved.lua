-- NOT RETAIL. RecallImproved (1.0.0.132 script, 7 s channel): its Recall buff lasts 6.9 s, as Riot's server announced it (409 of 411 in the
-- 1.0.0.150/151 replays); the 132 script gives the 7.9 s of the plain recall. TeleportHomeImproved.troy stays without a removal on success, as
-- there (122 removals for 441 effects, all of cancelled channels).
Patches = {
  { Global = "ChannelingStartBuildingBlocks", Function = "BBSpellBuffAdd", Set = { Duration = 6.9 } },
}

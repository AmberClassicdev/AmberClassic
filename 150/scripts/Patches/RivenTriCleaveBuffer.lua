-- NOT RETAIL. RivenTriCleaveBuffer, a Broken Wings (Q) press taken during the strike before it (1.0.0.132 script). The strike it releases adds
-- RivenTriCleaveBufferB for 0.4 s, then this script renews that buff with 0.25 s. Riot's 1.0.0.151 servers let the third strike out 0.51 to
-- 0.58 s after a released second one (37 of 37 with the third press taken early too; Riven has no change in the 1.0.0.151 notes), two update
-- passes: the renewal did not shorten the buff. Ours did, and the third strike left 0.37 s after the second. No other renewal of the replays
-- shows the case, so the add keeps the 0.4 s here instead of a rule for every buff.
Patches = {
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "RivenTriCleaveBufferB" }, Set = { Duration = 0.4 } },
}

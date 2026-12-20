-- NOT RETAIL. OlafAxeThrow (1.0.0.132 script: the axe in flight, its hit and its landing). The 132 script adds olafSlow twice to a unit the
-- axe passes through and that stands where it lands (TargetExecute, then the landing area of BuffOnMissileEnd), as BUFF_STACKS_AND_OVERLAPS
-- (MaxStack 100): two slows on the unit, multiplied together, ending one after the other. Riot's 1.0.0.150/151 servers never showed a second
-- stack: 929 olafSlow adds (47 in 150/1501 replays, 882 in 151), all with count 1, and the 87 updates of an olafSlow slot (0x1C) all carry
-- count 1 with the full 2.5 s, the slow ending 2.5 s after the update (151 replay 0b45a6be, 133.93 s: add, 133.96 update, 136.52 removal).
-- The second slow renews the first: BUFF_RENEW_EXISTING, one stack, in both places.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "olafSlow" },
    Set = { BuffAddType = BUFF_RENEW_EXISTING, MaxStack = 1 } },
  { Global = "BuffOnMissileEndBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "olafSlow" },
    Set = { BuffAddType = BUFF_RENEW_EXISTING, MaxStack = 1 } },
}

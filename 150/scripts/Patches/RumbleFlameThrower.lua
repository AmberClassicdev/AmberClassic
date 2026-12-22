-- NOT RETAIL. RumbleFlameThrower, Flamespitter (Q) (1.0.0.132 script), with the 1.0.0.141 change (patch notes 1.0.0.141, wiki of October 2012:
-- "Flamespitter now more responsive especially while moving and turning"). 132 sprays every 0.5 s. Riot's server sprayed on every pass (0.26 s, 156
-- casts of the 1.0.0.152 replays 432f7b1c and 52e0563c; no 150 or 151 replay has a Rumble, and 1.0.0.152 has no note on it), and a unit
-- burned again 0.5 s after its last burn (1 442 of 1 490 gaps): the buff of the 150 stubs, RumbleFlameThrowerBurn, which the sprays add.
-- The flames at the barrel are drawn by the first nine sprays, half a second each (9 in 154 of 156 casts, the last one 2.08 s after the first).
-- 0.2 stands for "every pass": the holder's pass comes 0.23 to 0.27 s after the last.
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBExecutePeriodically", Where = { TrackTimeVar = "LastTimeExecuted" },
    Set = { TimeBetweenExecutions = 0.2 } },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBIf", Where = { Src1Var = "Counter" },
    Set = { Value2 = 9, CompareOp = CO_LESS_THAN_OR_EQUAL } },
}

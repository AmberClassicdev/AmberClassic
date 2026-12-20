-- NOT RETAIL. AlZaharNullZone, Null Zone (1.0.0.132 script) with the 1.0.0.143 change (Malzahar's patch history on the League of Legends wiki):
-- "Damage now starts 0.25 seconds after casting." The 132 zone ticks at once and then every second (BBExecutePeriodically 1 s,
-- ExecuteImmediately); here the first tick is 0.25 s after the zone appears and the next ones every second from there (0.25, 1.25 ... 4.25 s
-- of the 5 s zone: five ticks, as in 132). "Removed: Cast time" and casting while moving are the 150 data's (Flags 115716: instant cast).
-- An instant cast has no cast animation of its own: Riot's 1.0.0.151 server plays Spell2 (the record's AnimationName) on Malzahar at each cast,
-- 89 of 89 Null Zones in 73 replays (PlayAnimation flags 0: no loop, no lock, blended; Malzahar unchanged in 151). The 132 script, written for a
-- cast with a cast time, has no such block.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Append = {
      { Function = BBPlayAnimation, Params = { AnimationName = "Spell2", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = true, Lock = false } },
    } },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBExecutePeriodically", Where = { TrackTimeVar = "LastTimeExecuted" },
    Set = { ExecuteImmediately = false } },
  -- The periodic's clock starts 0.75 s in the past, so its first second is due 0.25 s after the zone appears.
  { Global = "OnBuffActivateBuildingBlocks", Append = {
      { Function = BBGetTime, Params = { DestVar = "Now" } },
      { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Value = 0.75, MathOp = MO_SUBTRACT, DestVar = "LastTimeExecuted", DestVarTable = "InstanceVars" } },
    } },
}

-- NOT RETAIL. Grez's Spectral Lantern (1.0.0.150). UNIQUE Passive: basic attacks against minions and monsters have a 20% chance to deal
-- 300 bonus magic damage. UNIQUE Active: a stealth-detecting mist reveals the target area (1 minute cooldown). Numbers: the item description of patch 1.0.0.150 (wiki item page of that patch).
-- The passive is exactly the 1.0.0.132 MadredsRazors buff (20% chance, 300 magic damage), kept alive as Madred's Razors (3106) keeps it,
-- and left off while the holder has Wriggle's Lantern's. The active is the record's HextechSweeper, the 1.0.0.132 script: its mist lasts
-- 6 seconds where the 1.0.0.150 description says 10.
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 9, TrackTimeVar = "LastWindow", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = true }, SubBlocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "WriggleLantern" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "MadredsRazors", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 10, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    } },
  } },
}

-- NOT RETAIL. Wooglet's Witchcap (1.0.0.150): UNIQUE Passive +10% Movement Speed, UNIQUE Passive: Increases Ability Power by 25%.
-- The record gives the 100 Ability Power; the two unique passives are the release's buff Witchcap (Spells/Witchcap.lua). Numbers: the item description of patch 1.0.0.150 (wiki item page of that patch).
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 9, TrackTimeVar = "LastWindow", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = true }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "Witchcap", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 10, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  } },
}

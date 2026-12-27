-- NOT RETAIL: written for Amberline (150/scripts/README.md). Umbra Blades, the buff that explains Nocturne's passive. The 1.0.0.150 client has its record,
-- its (empty) script and its tooltip (game_buff_tooltip_NocturneUmbraBladesTooltip: "heals himself for @f1@ per target hit"); the 1.0.0.132 scripts do not
-- know it. Riot's servers put it on him as an aura at the start of the game with the heal as first value, 10 then 18 from level 7 (two 1.0.0.151
-- replays), and took it off at his first death (the script does not say PersistsThroughDeath).
-- The heal by level: NocturneUmbraBlades and NocturneUmbraBladesAttack (BbScriptOverrides.Line150.JtoR.cs, V1.0.0.140b).
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 10, TrackTimeVar = "TooltipTime", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = true }, SubBlocks = {
    { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "Level" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Heal", SrcValueByLevel = { 10, 10, 10, 10, 10, 10, 18, 18, 18, 18, 18, 18, 26, 26, 26, 26, 26, 26 } } },
    { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "Heal", Index = 1 } },
  } },
}

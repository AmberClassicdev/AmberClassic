-- NOT RETAIL. ShenStandUnited (1.0.0.132 script) with the 1.0.0.134 change "Channel time increased to 3 seconds from 2.5" (patch notes
-- 1.0.0.134; Shen's patch history on the League of Legends wiki; the 150 tooltip: "After channeling for @Effect3Amount@ seconds", Effect3 = 3).
-- The engine reads the channel time from the script's ChannelDuration global. The shield's numbers and duration are rows (BbScriptOverrides.Line150.StoZ.cs).
Patches = {
  { Global = "ChannelDuration", Value = 3 },
}

-- NOT RETAIL: written for Amberline (150/scripts/README.md). Power Chord, the buff that explains Sona's passive (Patches/CharScriptSona.lua adds it). The
-- 1.0.0.150 tooltip: "the next basic attack deals @f1@ bonus magic damage". Riot's servers sent 18 at level 1 and 10 more per level (five 1.0.0.151
-- replays, to 188 at level 18), which is what the three attacks deal (8 + 10 per level, SonaHymnofValorAttackUpgrade.lua).
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 10, TrackTimeVar = "TooltipTime", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = true }, SubBlocks = {
    { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "Level" } },
    { Function = BBMath, Params = { Src1Var = "Level", Src1Value = 0, Src2Value = 10, DestVar = "ChordDamage", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "ChordDamage", Src1Value = 0, Src2Value = 8, DestVar = "ChordDamage", MathOp = MO_ADD } },
    { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "ChordDamage", Index = 1 } },
  } },
}

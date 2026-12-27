-- NOT RETAIL. Summon Voidling's passive buff (1.0.0.132 script, Malzahar). The 1.0.0.150 buff tooltip (game_buff_tooltip_AlZaharSummonVoidling, the name the
-- 150 stub gives this buff) says "Voidlings have @f1@ Health and @f2@ Damage"; the 132 script never fills them. Riot's servers did (0x7D, one
-- 1.0.0.150 replay and three of 1.0.0.151): 250 and 25 at level 1, then 50 and 5 more per level, looked at every 10 s. It is what the voidling gets: 200 health and
-- 20 damage (the MalzaharVoidling record of 1.0.0.150) plus 50 and 5 per level (AlZaharSummonVoidling, 1.0.0.132).
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Append = {
    { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 10, TrackTimeVar = "TooltipTime", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = true }, SubBlocks = {
      { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "Level" } },
      { Function = BBMath, Params = { Src1Var = "Level", Src1Value = 0, Src2Value = 50, DestVar = "VoidlingHealth", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "VoidlingHealth", Src1Value = 0, Src2Value = 200, DestVar = "VoidlingHealth", MathOp = MO_ADD } },
      { Function = BBMath, Params = { Src1Var = "Level", Src1Value = 0, Src2Value = 5, DestVar = "VoidlingDamage", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "VoidlingDamage", Src1Value = 0, Src2Value = 20, DestVar = "VoidlingDamage", MathOp = MO_ADD } },
      { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "VoidlingHealth", Index = 1 } },
      { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "VoidlingDamage", Index = 2 } },
    } },
  } },
}

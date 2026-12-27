-- NOT RETAIL. Loaded Dice's gold count (SecondSight, 1.0.0.132 script, which still runs on 1.0.0.150). The 1.0.0.150 buff tooltip has a line the
-- 132 script never fills: game_buff_tooltip_Second_Sight "Total Gold Hustled: @f1@", so it stayed at 0 for Twisted Fate and his allies.
-- Riot's servers sent it as the buff's first tooltip value (0x7D), each holder his own: +2 on each of his own kills, nothing before the first.
-- The buff runs out when Twisted Fate is dead for 5 s and is added again after; the new one opens on the total reached (1.0.0.150 replay
-- 14aa14e8, Yorick 104, 106, then 116 on the next buff he is seen with; 1.0.0.151 replay 4e14c5d9, Twisted Fate 160, 160, 162 ... 628, 628, 630).
-- The total therefore outlives the buff: SecondSightTally.lua, one stack per kill, stays on the holder.
Patches = {
  { Global = "BuffOnKillBuildingBlocks", Append = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SecondSightTally", BuffAddType = BUFF_STACKS_AND_RENEWS,
        StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 25000, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
    { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "SecondSightTally", DestVar = "Kills" } },
    { Function = BBMath, Params = { Src1Var = "Kills", Src1Value = 0, Src2Value = 2, MathOp = MO_MULTIPLY, DestVar = "Hustled" } },
    { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "Hustled", Index = 1 } },
  } },
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "SecondSightTally", DestVar = "Kills" } },
    { Function = BBIf, Params = { Src1Var = "Kills", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "Kills", Src1Value = 0, Src2Value = 2, MathOp = MO_MULTIPLY, DestVar = "Hustled" } },
      { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "Hustled", Index = 1 } },
    } },
  } },
}

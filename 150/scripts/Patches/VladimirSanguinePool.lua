-- NOT RETAIL. VladimirSanguinePool (1.0.0.132 script) with the 1.0.0.143 change "Sanguine Pool: movement speed bonus now decays over time" (Vladimir's
-- patch history on the League of Legends wiki, V1.0.0.143). The 132 script holds +37.5% for one second and drops it at once. Riot's 1.0.0.151 replay
-- 77d78e84 (44 pools; Vladimir is unchanged in 151) replicates the bonus halved on every pass of its holder: 37.5%, 18.75%, 9.375%, 4.6875%, then
-- none one second in.
Patches = {
  { Global = "BuffOnUpdateStatsBuildingBlocks", Function = "BBExecutePeriodically", Where = { TrackTimeVar = "LastTimeExecuted2" }, Count = 1, Before = {
      { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.25, TrackTimeVar = "HasteDecay150", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = false },
        SubBlocks = {
          { Function = BBMath, Params = { Src1Var = "HasteBoost", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0.5, DestVar = "HasteBoost", DestVarTable = "InstanceVars", MathOp = MO_MULTIPLY } },
        } },
    } },
}

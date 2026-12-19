-- NOT RETAIL. Perseverance's regeneration, 1.0.0.150 (GarenRecouperateOn.lua runs the passive): 0.5% of Garen's maximum health each second
-- (150 passive text), from one second after it starts.
BuffOnUpdateActionsBuildingBlocks = {
  {Function = BBExecutePeriodically, Params = {TimeBetweenExecutions = 1, TrackTimeVar = "LastHeal", TrackTimeVarTable = "InstanceVars",
    ExecuteImmediately = false}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD}, SubBlocks = {
      {Function = BBGetPAROrHealth, Params = {DestVar = "MaxHealth", OwnerVar = "Owner", Function = GetMaxHealth, PARType = PAR_MANA}},
      {Function = BBMath, Params = {Src1Var = "MaxHealth", Src1Value = 0, Src2Value = 0.005, DestVar = "Heal", MathOp = MO_MULTIPLY}},
      {Function = BBIncHealth, Params = {TargetVar = "Owner", Delta = 0, DeltaVar = "Heal", HealerVar = "Owner"}},
    }},
  }},
}

-- NOT RETAIL. Overlord's Bloodmail's heal (1.0.0.150): 200 Health over 5 seconds, five heals of 40, the first at once. A new takedown
-- replaces the buff and starts the five again. Numbers: the item description of patch 1.0.0.150 (wiki item page of that patch).
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "HealsLeft", DestVarTable = "InstanceVars", SrcValue = 5 } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "env_manaheal.troy", Flags = 0, EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 1, TrackTimeVar = "LastHeal", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = true }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "HealsLeft", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBIncHealth, Params = { TargetVar = "Owner", HealerVar = "Owner", Delta = 40 } },
      { Function = BBMath, Params = { Src1Var = "HealsLeft", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, DestVar = "HealsLeft", DestVarTable = "InstanceVars", MathOp = MO_SUBTRACT } },
    } },
  } },
}

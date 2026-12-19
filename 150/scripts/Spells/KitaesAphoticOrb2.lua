-- NOT RETAIL. Blackfire Torch's burn (1.0.0.150): InstanceVars.Tick magic damage each second, three times. Numbers: the item description of patch 1.0.0.150 (wiki item page of that patch).
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Tick", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "TicksLeft", DestVarTable = "InstanceVars", SrcValue = 3 } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "brandblaze_hotfoot.troy", Flags = 0, EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 1, TrackTimeVar = "LastTick", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = false }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "TicksLeft", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Damage", SrcVar = "Tick", SrcVarTable = "InstanceVars" } },
      { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", TargetVar = "Owner", Damage = 0, DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PERIODIC, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = true } },
      { Function = BBMath, Params = { Src1Var = "TicksLeft", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, DestVar = "TicksLeft", DestVarTable = "InstanceVars", MathOp = MO_SUBTRACT } },
    } },
  } },
}

-- Nautilus, Titan's Wrath: the burn, Effect4 + Coefficient * AP of NautilusPiercingGaze over 2 s, in four ticks of 0.5 s (see
-- NautilusPiercingGaze.lua). NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Level", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", SrcVar = "Level", SrcVarTable = "InstanceVars" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Total", SpellName = "NautilusPiercingGaze", Effect = 4, LevelVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Total", Src1Value = 0, Src2Value = 0.25, DestVar = "Tick", DestVarTable = "InstanceVars",
      MathOp = MO_MULTIPLY } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "NautilusPiercingGaze", DataField = "Coefficient" } },
  { Function = BBMath, Params = { Src1Var = "Ratio", Src1Value = 0, Src2Value = 0.25, DestVar = "TickRatio", DestVarTable = "InstanceVars",
      MathOp = MO_MULTIPLY } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.5, TrackTimeVar = "LastTick", TrackTimeVarTable = "InstanceVars",
      ExecuteImmediately = false }, SubBlocks = {
    { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Owner", Damage = 0,
        DamageVar = "Tick", DamageVarTable = "InstanceVars", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLPERSIST,
        PercentOfAttack = 1, SpellDamageRatio = 0, SpellDamageRatioVar = "TickRatio", SpellDamageRatioVarTable = "InstanceVars",
        PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  } },
}

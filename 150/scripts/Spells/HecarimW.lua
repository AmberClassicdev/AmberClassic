-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Spirit of Dread: Effect2 (80/125/170/215/260) + Coefficient (0.8) ability power magic damage over Effect3 (4) s to the enemies within
-- 575 (CastRadius), in eight ticks. Each of them carries HecarimDefileLifeLeech while within reach: Hecarim heals Effect1 (10-30)% of
-- the damage it takes from any source, at most Effect4 (60-180) from minions over the cast. Reconstruction: the tick spacing (0.5 s) and
-- the half-second leech mark are the RiotZed 4.17 kit's.
SelfExecuteBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { EffectName = "Hecarim_W_cas.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Total", Effect = 2 } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 1 } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower" } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
  { Function = BBMath, Params = { Src1Var = "Total", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVar = "Total" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "NextBuffVars", DestVar = "Duration", Effect = 3 } },
  { Function = BBMath, Params = { Src1Var = "Duration", Src1VarTable = "NextBuffVars", Src1Value = 0, Src2Value = 0.5, MathOp = MO_DIVIDE, DestVar = "Ticks" } },
  { Function = BBMath, Params = { Src1Var = "Total", Src1Value = 0, Src2Var = "Ticks", Src2Value = 0, MathOp = MO_DIVIDE, DestVarTable = "NextBuffVars", DestVar = "TickDamage" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "HealPercent", Effect = 1 } },
  { Function = BBMath, Params = { Src1Var = "HealPercent", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVarTable = "CharVars", DestVar = "HealShare" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "CharVars", DestVar = "MinionCap", Effect = 4 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "MinionHealed", SrcValue = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "HecarimW", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 0, DurationVar = "Duration", DurationVarTable = "NextBuffVars", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "TickDamage", RequiredVarTable = "InstanceVars" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Hecarim_Defile.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TrackTimeVarTable = "InstanceVars", TrackTimeVar = "LastTick", ExecuteImmediately = true, TimeBetweenExecutions = 0.5 }, SubBlocks = {
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 575, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "HecarimDefileLifeLeech", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Damage, Duration = 0.6, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      { Function = BBApplyDamage, Params = { TargetVar = "Unit", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "TickDamage", DamageVarTable = "InstanceVars", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PERIODIC, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    } },
  } },
}

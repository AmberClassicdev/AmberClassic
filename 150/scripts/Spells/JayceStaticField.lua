-- NOT RETAIL. Lightning Field, 1.0.0.150 (Jayce released in 1.0.0.140). The globals are the 150 file's. The active is this script's buff on
-- Jayce for Effect2 seconds: enemies within JayceStaticField's cast range (as the RiotZed public source reads it) take Effect4
-- (+ Coefficient x ability power) magic damage over the duration (150 tooltip), here in ticks every 0.5 s from the cast (the tick rate is
-- this file's choice). The passive mana is in JayceStanceHammer.lua.
-- jaycestaticstormshock.troy and jaycestaticstorm_aura.troy, which the 150 file preloads, are drawn on Jayce's chest buff bone at the cast
-- and left to end by themselves (the RiotZed public source's notes of 4.16 traffic, kit.jayce.w-effects-416).
-- Full Metal Jayce (skin 1) gets the _skn1 twin of an effect where the 150 files have one (the 150 file of the spell preloads both).
SelfExecuteBuildingBlocks = {
  {Function = BBGetSpellEffect, Params = {DestVar = "Duration", Effect = 2}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Total", Effect = 4}},
  {Function = BBMath, Params = {Src1Var = "Duration", Src1Value = 0, Src2Value = 0.5, DestVar = "Ticks", MathOp = MO_DIVIDE}},
  {Function = BBMath, Params = {Src1Var = "Total", Src2Var = "Ticks", Src1Value = 0, Src2Value = 0, DestVar = "TickDamage", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE}},
  {Function = BBGetSpellCoefficient, Params = {DestVar = "APRatio", Coefficient = 1}},
  {Function = BBMath, Params = {Src1Var = "APRatio", Src2Var = "Ticks", Src1Value = 0, Src2Value = 0, DestVar = "TickRatio", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JayceStaticField", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Duration",
    BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
}
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "TickDamage", RequiredVarTable = "InstanceVars"}},
  {Function = BBRequireVar, Params = {RequiredVar = "TickRatio", RequiredVarTable = "InstanceVars"}},
  {Function = BBGetSkinID, Params = {UnitVar = "Owner", SkinIDVar = "JayceSkin"}},
  {Function = BBIf, Params = {Src1Var = "JayceSkin", Value2 = 1, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "jaycestaticstormshock_skn1.troy", Flags = 0, EffectIDVar = "Shock", BoneName = "C_BUFFBONE_GLB_CHEST_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "jaycestaticstormshock.troy", Flags = 0, EffectIDVar = "Shock", BoneName = "C_BUFFBONE_GLB_CHEST_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "jaycestaticstorm_aura.troy", Flags = 0, EffectIDVar = "Aura", BoneName = "C_BUFFBONE_GLB_CHEST_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
BuffOnUpdateActionsBuildingBlocks = {
  {Function = BBExecutePeriodically, Params = {TimeBetweenExecutions = 0.5, TrackTimeVar = "LastTick", TrackTimeVarTable = "InstanceVars",
    ExecuteImmediately = true}, SubBlocks = {
    {Function = BBGetSpellEffect, Params = {DestVar = "Radius", DataField = "CastRange", SpellName = "JayceStaticField"}},
    {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
      {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
        DamageVar = "TickDamage", DamageVarTable = "InstanceVars", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLPERSIST,
        PercentOfAttack = 1, SpellDamageRatio = 0, SpellDamageRatioVar = "TickRatio", SpellDamageRatioVarTable = "InstanceVars",
        PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
    }},
  }},
}

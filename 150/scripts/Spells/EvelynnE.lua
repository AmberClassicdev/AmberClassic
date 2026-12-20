-- NOT RETAIL. Ravage, 1.0.0.150 (kit remade in 1.0.0.143, range 185 -> 225 in 1.0.0.146). The globals are the 150 file's. Evelynn slashes her
-- target twice (1.0.0.143 notes), each strike EvelynnE Effect1 (+ Coefficient x ability power) (+ 40% of bonus attack damage, the notes'
-- number; the 150 data has no field for it) magic damage, then gains EvelynnE Effect4 percent attack speed for Effect2 seconds (this script's
-- buff, EvelynnE). Both strikes land at once: the notes give no delay between them. A champion hit adds a Dark Frenzy stack.
-- Dark Frenzy's passive (EvelynnWPassive.lua): a champion hit adds a stack once W is learned.
local Frenzy = {Function = BBIf, Params = {Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO}, SubBlocks = {
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "WLevel", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBIf, Params = {Src1Var = "WLevel", Value2 = 0, CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBGetSpellEffect, Params = {DestVar = "FrenzyTime", Effect = 2, SpellName = "EvelynnW", LevelVar = "WLevel"}},
    {Function = BBGetSpellEffect, Params = {DestVar = "FrenzyMax", Effect = 5, SpellName = "EvelynnW", LevelVar = "WLevel"}},
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EvelynnWPassive", BuffAddType = BUFF_STACKS_AND_RENEWS,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 0, MaxStackVar = "FrenzyMax", NumberOfStacks = 1, Duration = 0,
      DurationVar = "FrenzyTime", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  }},
}}
local Strike = {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0,
  DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
  SpellDamageRatioVar = "APRatio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}}
TargetExecuteBuildingBlocks = {
  {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 1}},
  {Function = BBGetSpellCoefficient, Params = {DestVar = "APRatio", Coefficient = 1}},
  {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Owner", DestVar = "TotalAD"}},
  {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseAD"}},
  {Function = BBMath, Params = {Src1Var = "TotalAD", Src2Var = "BaseAD", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_SUBTRACT}},
  {Function = BBMath, Params = {Src1Var = "BonusAD", Src1Value = 0, Src2Value = 0.4, DestVar = "BonusAD", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "BonusAD", Src2Var = "BaseDamage", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Target", EffectName = "evelynn_e_tar.troy", Flags = 0, EffectIDVar = "Hit",
    TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
    FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  Strike,
  Strike,
  Frenzy,
  {Function = BBGetSpellEffect, Params = {DestVar = "Speed", Effect = 4}},
  {Function = BBMath, Params = {Src1Var = "Speed", Src1Value = 0, Src2Value = 100, DestVar = "AttackSpeed", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE}},
  {Function = BBGetSpellEffect, Params = {DestVar = "SpeedTime", Effect = 2}},
  -- Riot's 1.0.0.151 server sent EvelynnE for 3.25 s (170 of 170), a quarter second over the record's 3.
  {Function = BBMath, Params = {Src1Var = "SpeedTime", Src1Value = 0, Src2Value = 0.25, MathOp = MO_ADD, DestVar = "SpeedTime"}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EvelynnE", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "SpeedTime",
    BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
}
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "AttackSpeed", RequiredVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", DeltaVar = "AttackSpeed", DeltaVarTable = "InstanceVars",
    Delta = 0}},
}

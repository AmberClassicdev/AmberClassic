-- NOT RETAIL. Agony's Embrace, 1.0.0.150 (kit remade in 1.0.0.143; the ability power ratio went from 2% to 1% per 100 in 1.0.0.150). The
-- globals are the 150 file's. Every enemy within EvelynnR's cast radius of the point takes (EvelynnR Effect1 + Coefficient x ability power)
-- percent of its maximum health as magic damage (the 1.0.0.143 notes say maximum health) and is slowed by Effect2 percent for Effect3 seconds
-- (EvelynnRSlow). Evelynn gains a shield of Effect4 per champion hit, for 6 s (the notes' "up to 6 seconds"; EvelynnRShield). Riot's
-- 1.0.0.151 traffic (21 casts with a champion hit) adds EvelynnRShield and Evelynn_R_shield.troy 0.38 to 0.62 s after the hit (mean 0.48),
-- never with it: the shield waits 0.5 s (EvelynnRShieldDelay.lua; the 0.5 is a choice from that mean).
-- A champion hit adds a Dark Frenzy stack.
-- Dark Frenzy's passive (EvelynnWPassive.lua): a champion hit adds a stack once W is learned.
local Frenzy = {Function = BBIf, Params = {Src1Var = "Unit", CompareOp = CO_IS_TYPE_HERO}, SubBlocks = {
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
SelfExecuteBuildingBlocks = {
  {Function = BBGetCastSpellTargetPos, Params = {DestVar = "TargetPos"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Radius", DataField = "CastRadius"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "BasePercent", Effect = 1}},
  {Function = BBGetSpellCoefficient, Params = {DestVar = "APRatio", Coefficient = 1}},
  {Function = BBGetStat, Params = {Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower"}},
  {Function = BBMath, Params = {Src1Var = "AbilityPower", Src2Var = "APRatio", Src1Value = 0, Src2Value = 0, DestVar = "APPercent", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "APPercent", Src2Var = "BasePercent", Src1Value = 0, Src2Value = 0, DestVar = "Percent", MathOp = MO_ADD}},
  {Function = BBMath, Params = {Src1Var = "Percent", Src1Value = 0, Src2Value = 100, DestVar = "Fraction", MathOp = MO_DIVIDE}},
  {Function = BBGetSpellEffect, Params = {DestVar = "SlowPercent", Effect = 2}},
  {Function = BBMath, Params = {Src1Var = "SlowPercent", Src1Value = 0, Src2Value = -100, DestVar = "MoveSpeedMod", MathOp = MO_DIVIDE}},
  {Function = BBGetSpellEffect, Params = {DestVar = "SlowTime", Effect = 3}},
  {Function = BBGetSpellEffect, Params = {DestVar = "ShieldPerChampion", Effect = 4}},
  {Function = BBSetVarInTable, Params = {DestVar = "Shield", SrcValue = 0}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "TargetPos", EffectName = "evelynn_r_cas.troy", Flags = 0,
    EffectIDVar = "Cast", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "TargetPos", Range = 0, RangeVar = "Radius",
    Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
    {Function = BBGetPAROrHealth, Params = {DestVar = "MaxHealth", OwnerVar = "Unit", Function = GetMaxHealth, PARType = PAR_MANA}},
    {Function = BBMath, Params = {Src1Var = "MaxHealth", Src2Var = "Fraction", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_MULTIPLY}},
    {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
      DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
      PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
    {Function = BBSetVarInTable, Params = {DestVar = "MoveSpeedMod", DestVarTable = "NextBuffVars", SrcVar = "MoveSpeedMod"}},
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Unit", AttackerVar = "Owner", BuffName = "EvelynnRSlow", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "SlowTime",
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
    {Function = BBIf, Params = {Src1Var = "Unit", CompareOp = CO_IS_TYPE_HERO}, SubBlocks = {
      {Function = BBMath, Params = {Src1Var = "Shield", Src2Var = "ShieldPerChampion", Src1Value = 0, Src2Value = 0, DestVar = "Shield", MathOp = MO_ADD}},
    }},
    Frenzy,
  }},
  {Function = BBIf, Params = {Src1Var = "Shield", Value2 = 0, CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "Shield", DestVarTable = "NextBuffVars", SrcVar = "Shield"}},
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EvelynnRShieldDelay", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.5, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
  }},
}

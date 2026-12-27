-- NOT RETAIL. Ravage, 1.0.0.150 (kit remade in 1.0.0.143, range 185 -> 225 in 1.0.0.146). The globals are the 150 file's. Evelynn slashes her
-- target twice (1.0.0.143 notes), each strike EvelynnE Effect1 (+ Coefficient x ability power) (+ 40% of bonus attack damage, the notes'
-- number; the 150 data has no field for it) magic damage, then gains EvelynnE Effect4 percent attack speed for Effect2 seconds (this script's
-- buff, EvelynnE). A champion hit adds a Dark Frenzy stack per strike.
-- Dark Frenzy's passive (EvelynnWPassive.lua): a champion hit adds a stack once W is learned.
-- Riot's 1.0.0.151 traffic (12 games with Evelynn, no 151 change to her; 172 casts): at the hit, the EvelynnE buff, then the first strike,
-- then both Dark Frenzy stacks on a champion (two counts in the frame), Evelynn_E_tar.troy twice (this create, flags 0x20 on the unit, and the
-- record's hit effect at spine with Evelynn as the fourth id: BbHookRouter.RecordHitBesideScript); the second strike, same amount, comes
-- 0.03 to 0.29 s later, spread evenly (median 0.15): the target's next pass, every 0.26 s, whatever its phase. EvelynnEStrike.lua therefore
-- ends at the first pass after the strike (0.01 s); with 0.15 s of its own it struck 0.15 to 0.42 s later.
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
-- Her basic attack is ready again as the slash ends: Riot's servers (1.0.0.146, 151 and 152) followed 13 of the 14 casts made well before her
-- next attack was due with an attack 0.22 to 0.27 s after the cast, and a swing in its windup began again (49 of 49).
SelfExecuteBuildingBlocks = {
  {Function = BBCancelAutoAttack, Params = {TargetVar = "Owner", Reset = true}},
}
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
  {Function = BBGetSpellEffect, Params = {DestVar = "Speed", Effect = 4}},
  {Function = BBMath, Params = {Src1Var = "Speed", Src1Value = 0, Src2Value = 100, DestVar = "AttackSpeed", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE}},
  {Function = BBGetSpellEffect, Params = {DestVar = "SpeedTime", Effect = 2}},
  -- Riot's 1.0.0.151 server sent EvelynnE for 3.25 s (170 of 170), a quarter second over the record's 3.
  {Function = BBMath, Params = {Src1Var = "SpeedTime", Src1Value = 0, Src2Value = 0.25, MathOp = MO_ADD, DestVar = "SpeedTime"}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EvelynnE", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "SpeedTime",
    BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  Strike,
  Frenzy,
  Frenzy,
  {Function = BBGetStat, Params = {Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower"}},
  {Function = BBMath, Params = {Src1Var = "AbilityPower", Src2Var = "APRatio", Src1Value = 0, Src2Value = 0, DestVar = "APDamage", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "Damage", Src2Var = "APDamage", Src1Value = 0, Src2Value = 0, DestVar = "Damage", DestVarTable = "NextBuffVars",
    MathOp = MO_ADD}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "EvelynnEStrike", BuffAddType = BUFF_STACKS_AND_OVERLAPS,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 100, NumberOfStacks = 1, Duration = 0.01, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
}
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "AttackSpeed", RequiredVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", DeltaVar = "AttackSpeed", DeltaVarTable = "InstanceVars",
    Delta = 0}},
}

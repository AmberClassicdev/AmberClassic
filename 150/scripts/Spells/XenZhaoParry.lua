-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only; it preloads MoveAway and drops the 1.0.0.132
-- XenZhaoSweepArmor). Crescent Sweep after the 1.0.0.143 rework (150 tooltip game_spell_tooltip_XenZhaoParry; Xin Zhao's patch history on the
-- League of Legends wiki, V1.0.0.143 "Displaces all non-Challenged targets upon activation"; notes of patch 1.0.0.143; Xin Zhao's wiki page of
-- October 2012: "125 / 225 / 325 (+100% bonus AD)" plus 15% of current health, "15 / 20 / 25" armor and magic resistance per champion hit):
--   each enemy around him takes Effect1 (+ Coefficient x bonus attack damage) + 15% of its current health as physical damage;
--   every unit hit but the one he has challenged (XenZhaoIntimidate) is knocked back;
--   he gains Effect3 armor and magic resistance per champion hit, for 6 seconds.
-- Kept from the 1.0.0.132 script: the 500 radius, the 600 cap of the damage to units that are not champions, the stealth rule and the effects.
-- Choice, no 2012 source: the knockback (the shared MoveAway buff, 0.5 s, 1200 a second, gravity 10) ends 600 units from where Xin Zhao stands.
-- The speed, gravity and time are the 4.17 server's (RiotZed/Sundial, content/kits/xinzhao.lua, from 4.17 traffic, where the pushes were
-- 201 to 597 units long), and a landing 600 units from him fits those lengths for units 0 to 400 away; it is not documented for 1.0.0.150.
NotSingleTargetSpell = true
DoesntBreakShields = false
DoesntTriggerSpellCasts = false
CastingBreaksStealth = true
IsDamagingSpell = true
BuffTextureName = "XinZhao_CrescentSweep.dds"
BuffName = "XenZhaoParry"
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Resist", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "xenZiou_SelfShield_01_magic.troy", Flags = 0, EffectIDVar = "MRShield",
    EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false,
    FacesTarget = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "xenZiou_SelfShield_01.troy", BoneName = "C_BUFFBONE_GLB_CENTER_LOC", Flags = 0, EffectIDVar = "ArmorShield",
    EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false,
    FacesTarget = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "MRShield", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "ArmorShield", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncFlatSpellBlockMod, TargetVar = "Owner", DeltaVar = "Resist", DeltaVarTable = "InstanceVars", Delta = 0 } },
  { Function = BBIncStat, Params = { Stat = IncFlatArmorMod, TargetVar = "Owner", DeltaVar = "Resist", DeltaVarTable = "InstanceVars", Delta = 0 } },
}
SelfExecuteBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "BaseDamage", Effect = 1 } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "AdRatio" } },
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src2Var = "AdRatio", Src1Value = 0, Src2Value = 0, DestVar = "AdDamage", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "BaseDamage", Src2Var = "AdDamage", Src1Value = 0, Src2Value = 0, DestVar = "BaseDamage", MathOp = MO_ADD } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "xenZiou_ult_cas.troy", Flags = 0, EffectIDVar = "Cast",
    BoneName = "BUFFBONE_CSTM_WEAPON_1", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false,
    FacesTarget = false } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Center" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Center", DestVarTable = "NextBuffVars", SrcVar = "Center" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Distance", DestVarTable = "NextBuffVars", SrcValue = 600 } },
  { Function = BBSetVarInTable, Params = { DestVar = "IdealDistance", DestVarTable = "NextBuffVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Gravity", DestVarTable = "NextBuffVars", SrcValue = 10 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Speed", DestVarTable = "NextBuffVars", SrcValue = 1200 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Champions", SrcValue = 0 } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 500,
    Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
    { Function = BBGetPAROrHealth, Params = { DestVar = "CurrentHP", OwnerVar = "Unit", Function = GetHealth, PARType = PAR_MANA } },
    { Function = BBMath, Params = { Src1Var = "CurrentHP", Src1Value = 0, Src2Value = 0.15, DestVar = "PercentDmg", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "BaseDamage", Src2Var = "PercentDmg", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD } },
    { Function = BBGetStatus, Params = { TargetVar = "Unit", DestVar = "IsStealthed", Status = GetStealthed } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "xenZiou_utl_tar_02.troy", Flags = 0, EffectIDVar = "Hit2",
      TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "xenZiou_utl_tar.troy", Flags = 0, EffectIDVar = "Hit1",
      TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "xenZiou_utl_tar_03.troy", Flags = 0, EffectIDVar = "Hit3",
      TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    { Function = BBIf, Params = { Src1Var = "Unit", Value2 = true, CompareOp = CO_IS_NOT_HERO }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Damage", Value2 = 600, CompareOp = CO_GREATER_THAN }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Damage", SrcValue = 600 } },
      } },
    } },
    { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "Champions", Src1Value = 0, Src2Value = 1, DestVar = "Champions", MathOp = MO_ADD } },
    } },
    { Function = BBSetVarInTable, Params = { DestVar = "Struck", SrcValue = false } },
    { Function = BBIf, Params = { Src1Var = "IsStealthed", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Struck", SrcValue = true } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Struck", SrcValue = true } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBCanSeeTarget, Params = { ViewerVar = "Owner", TargetVar = "Unit", ResultVar = "CanSee" } },
      { Function = BBIf, Params = { Src1Var = "CanSee", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Struck", SrcValue = true } },
      } },
    } },
    { Function = BBIf, Params = { Src1Var = "Struck", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Unit", Damage = 0, DamageVar = "Damage",
        DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_PROC, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0,
        IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      { Function = BBIfNotHasBuff, Params = { OwnerVar = "Unit", CasterVar = "Owner", BuffName = "XenZhaoIntimidate" }, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Attacker", BuffName = "MoveAway", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 0.5, BuffVarsTable = "NextBuffVars", TickRate = 0,
          CanMitigateDuration = false, IsHiddenOnClient = false } },
      } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Champions", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "PerChampion", Effect = 3 } },
    { Function = BBMath, Params = { Src1Var = "Champions", Src2Var = "PerChampion", Src1Value = 0, Src2Value = 0, DestVar = "Resist", DestVarTable = "NextBuffVars",
      MathOp = MO_MULTIPLY } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true,
      BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 6, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadParticle, Params = { Name = "xenziou_selfshield_01_magic.troy" } },
  { Function = BBPreloadParticle, Params = { Name = "xenziou_selfshield_01.troy" } },
  { Function = BBPreloadParticle, Params = { Name = "xenziou_ult_cas.troy" } },
  { Function = BBPreloadParticle, Params = { Name = "xenziou_utl_tar_02.troy" } },
  { Function = BBPreloadParticle, Params = { Name = "xenziou_utl_tar.troy" } },
  { Function = BBPreloadParticle, Params = { Name = "xenziou_utl_tar_03.troy" } },
  { Function = BBPreloadSpell, Params = { Name = "moveaway" } },
}

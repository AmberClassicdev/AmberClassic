-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Decimate: Darius swings his axe around him. Every enemy within 425 (CastRadiusSecondary) takes 70/105/140/175/210 (Effect2) + 0.7 bonus
-- attack damage (Coefficient2, read at run time) physical damage; a champion beyond 270 (CastRange, the handle) is struck by the blade and takes 50% more (Effect1;
-- Coefficient 1.05 = 0.7 * 1.5 agrees). Every unit hit (not a structure) gets a Hemorrhage stack, as the 150 PreLoad (dariushemo,
-- dariushemointernal) says. The tooltip: only champions take the blade bonus. No Fury/heal of later patches.
-- darius_q_impact_spray.troy (preloaded by the 150 script) leaves the axe once, when the blade strikes a champion (the RiotZed 4.17
-- kit's reading of 4.17 games; bone BuffBone_Cstm_Weapon_1 of the 150 skeleton). DariusCleaveFx ends it with the swing.
-- Decimate is an Instacast record (SpellData Flags bit 2): the 150 client draws no clip for such a cast, so the server plays the record's
-- AnimationName (Spell1) in the cast frame, as Riot's 4.17 server did with this spell (RiotZed, A.castAnimation). Lock false: a locked
-- play would keep Darius from attacking until an unlock (the Jayce trap of 0.1.17).
SelfExecuteBuildingBlocks = {
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell1", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = true, Lock = false } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "darius_q_aoe_cast.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Fx", EffectIDVarTable = "NextBuffVars" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DariusCleaveFx", IsHiddenOnClient = true, BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 0.36, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBGetSpellEffect, Params = { DestVar = "BaseDamage", Effect = 2 } },
  { Function = BBGetSpellEffect, Params = { DestVar = "BladeBonus", Effect = 1 } },
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "RatioCoef", Coefficient = 2 } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Var = "RatioCoef", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Ratio" } },
  { Function = BBMath, Params = { Src1Var = "BaseDamage", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_ADD, DestVar = "InnerDamage" } },
  { Function = BBMath, Params = { Src1Var = "BladeBonus", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "BladeMultiplier" } },
  { Function = BBMath, Params = { Src1Var = "BladeMultiplier", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVar = "BladeMultiplier" } },
  { Function = BBMath, Params = { Src1Var = "InnerDamage", Src1Value = 0, Src2Var = "BladeMultiplier", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "OuterDamage" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Sprayed", SrcValue = false } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 425, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
    { Function = BBGetUnitPosition, Params = { UnitVar = "Unit", PositionVar = "UnitPos" } },
    { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "UnitPos", DestVar = "Distance" } },
    { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Blade", SrcValue = false } },
    { Function = BBIf, Params = { Src1Var = "Distance", Value2 = 270, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Blade", SrcValue = true } },
      } },
    } },
    { Function = BBIf, Params = { Src1Var = "Blade", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBApplyDamage, Params = { TargetVar = "Unit", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "OuterDamage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "darius_q_tar.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "chest", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      { Function = BBIf, Params = { Src1Var = "Sprayed", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Sprayed", SrcValue = true } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "darius_q_impact_spray.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "BuffBone_Cstm_Weapon_1", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "CleaveSpray", EffectIDVarTable = "CharVars" } },
      } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBApplyDamage, Params = { TargetVar = "Unit", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "InnerDamage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "darius_q_tar_inner.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "chest", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    } },
    { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
      { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "HemoBonusAD" } },
      { Function = BBMath, Params = { Src1Var = "HemoBonusAD", Src1Value = 0, Src2Value = 0.3, MathOp = MO_MULTIPLY, DestVar = "HemoRatio" } },
      { Function = BBMath, Params = { Src1Var = "HemoBase", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "HemoRatio", Src2Value = 0, MathOp = MO_ADD, DestVar = "HemoPerStack" } },
      { Function = BBMath, Params = { Src1Var = "HemoPerStack", Src1Value = 0, Src2Value = 0.25, MathOp = MO_MULTIPLY, DestVarTable = "NextBuffVars", DestVar = "DamageAmount" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "DariusHemo", BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_Damage, Duration = 5.1, MaxStack = 5, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "DariusHemoInternal", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 5.1, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0.03 } },
    } },
  } },
}

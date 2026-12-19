-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this buff with its name, icon and PreLoad only). Battle Cry's passive since
-- 1.0.0.143: every third basic attack that lands heals Xin Zhao for Effect1 (+ Coefficient x ability power) of XenZhaoBattleCry (150 tooltip:
-- "heals himself for @Effect1Amount@ (+@CharAbilityPower@) every third basic attack"; 26/32/38/44/50, 0.7). CharScriptXinZhao adds it once Battle
-- Cry is learned. The 1.0.0.132 file was an attack speed aura, which 1.0.0.143 removed (the active alone raises attack speed now).
-- Sources: the 150 tooltips (fontconfig_en_US 0.0.0.112), Xin Zhao's patch history on the League of Legends wiki (V1.0.0.143 rework, V1.0.0.144,
-- V1.0.0.148), the notes of patch 1.0.0.143 and Xin Zhao's wiki page of October 2012 (the last revision before 1.0.0.151).
NotSingleTargetSpell = false
DoesntTriggerSpellCasts = false
BuffTextureName = "XenZhao_BattleCry.dds"
BuffName = "XenZhaoBattleCryPassive"
PersistsThroughDeath = true
OnBuffActivateBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "xen_ziou_battleCry_passive.troy", Flags = 0, EffectIDVar = "PassivePart",
    EffectIDVarTable = "InstanceVars", BoneName = "BUFFBONE_CSTM_WEAPON_1", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner",
    SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false,
    FollowsGroundTilt = false, FacesTarget = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "PassivePart", EffectIDVarTable = "InstanceVars" } },
}
BuffOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Dodge, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "ComboCounter", Src1VarTable = "CharVars", Src1Value = 0, Src2Value = 1, DestVar = "ComboCounter",
        DestVarTable = "CharVars", MathOp = MO_ADD } },
      { Function = BBIf, Params = { Src1Var = "ComboCounter", Src1VarTable = "CharVars", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "ComboCounter", DestVarTable = "CharVars", SrcValue = 0 } },
        { Function = BBGetSlotSpellInfo, Params = { DestVar = "CryLevel", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
          OwnerVar = "Owner", Function = GetSlotSpellLevel } },
        { Function = BBGetSpellEffect, Params = { DestVar = "HealAmount", Effect = 1, SpellName = "XenZhaoBattleCry", LevelVar = "CryLevel" } },
        { Function = BBGetSpellCoefficient, Params = { DestVar = "HealRatio", SpellName = "XenZhaoBattleCry" } },
        { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower" } },
        { Function = BBMath, Params = { Src1Var = "AbilityPower", Src2Var = "HealRatio", Src1Value = 0, Src2Value = 0, DestVar = "HealBonus", MathOp = MO_MULTIPLY } },
        { Function = BBMath, Params = { Src1Var = "HealAmount", Src2Var = "HealBonus", Src1Value = 0, Src2Value = 0, DestVar = "HealAmount", MathOp = MO_ADD } },
        { Function = BBIncHealth, Params = { TargetVar = "Owner", Delta = 0, DeltaVar = "HealAmount", HealerVar = "Owner" } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "xenZiou_heal_passive.troy", Flags = 0, EffectIDVar = "HealPart",
          TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
      } },
    } },
  } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadParticle, Params = { Name = "xen_ziou_battlecry_passive.troy" } },
  { Function = BBPreloadParticle, Params = { Name = "xenziou_heal_passive.troy" } },
}

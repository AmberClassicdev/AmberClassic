-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). Battle Cry's active since the 1.0.0.143
-- rework: attack speed +Effect2 percent (40/50/60/70/80) for Effect3 seconds (5) (150 tooltip game_spell_tooltip_XenZhaoBattleCry). Its effects
-- are the 1.0.0.132 script's. Removed from the 1.0.0.132 script: the hits that took 1 s off his other cooldowns (1.0.0.143 notes: Battle Cry no
-- longer reduces cooldowns; Three Talon Strike does now) and XenZhaoBattleCryPH, which put the old passive aura back after the cooldown.
-- Sources: the 150 tooltip, Xin Zhao's patch history on the League of Legends wiki (V1.0.0.143) and his wiki page of October 2012.
NotSingleTargetSpell = false
DoesntTriggerSpellCasts = false
BuffTextureName = "XinZhao_BattleCry.dds"
BuffName = "XenZhaoBattleCry"
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "SelfASMod", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "xen_ziou_battleCry_cas_05.troy", Flags = 0, EffectIDVar = "BattleCryPH",
    EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "xen_ziou_battleCry_cas_03.troy", Flags = 0, EffectIDVar = "BattleCryPH",
    EffectIDVarTable = "InstanceVars", BoneName = "BUFFBONE_CSTM_WEAPON_1", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "xen_ziou_battleCry_cas_02.troy", Flags = 0, EffectIDVar = "BattleCryPH",
    EffectIDVarTable = "InstanceVars", BoneName = "R_BUFFBONE_GLB_HAND_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "xenZhiou_battleCry_active.troy", Flags = 0, EffectIDVar = "BattleCryPH",
    EffectIDVarTable = "InstanceVars", BoneName = "R_BUFFBONE_GLB_HAND_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "xenZhiou_battleCry_active.troy", Flags = 0, EffectIDVar = "BattleCryPH",
    EffectIDVarTable = "InstanceVars", BoneName = "L_BUFFBONE_GLB_HAND_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "xenZiou_battle_cry_weapon_01.troy", Flags = 0, EffectIDVar = "BattleCries",
    EffectIDVarTable = "InstanceVars", BoneName = "BUFFBONE_CSTM_WEAPON_1", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner",
    SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
    SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, TargetBoneName = "BUFFBONE_CSTM_WEAPON_4" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "BattleCries", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", DeltaVar = "SelfASMod", DeltaVarTable = "InstanceVars", Delta = 0 } },
}
SelfExecuteBuildingBlocks = {
  { Function = BBGetSpellEffect, Params = { DestVar = "SpeedPercent", Effect = 2 } },
  { Function = BBGetSpellEffect, Params = { DestVar = "CryDuration", Effect = 3 } },
  { Function = BBMath, Params = { Src1Var = "SpeedPercent", Src1Value = 0, Src2Value = 0.01, DestVar = "SelfASMod", DestVarTable = "NextBuffVars", MathOp = MO_MULTIPLY } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true,
    BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "CryDuration", BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadParticle, Params = { Name = "xen_ziou_battlecry_cas_05.troy" } },
  { Function = BBPreloadParticle, Params = { Name = "xen_ziou_battlecry_cas_03.troy" } },
  { Function = BBPreloadParticle, Params = { Name = "xen_ziou_battlecry_cas_02.troy" } },
  { Function = BBPreloadParticle, Params = { Name = "xenzhiou_battlecry_active.troy" } },
  { Function = BBPreloadParticle, Params = { Name = "xenziou_battle_cry_weapon_01.troy" } },
}

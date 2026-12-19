-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Hemorrhage's bleed on the target: one tick a second while the target bears DariusHemo from the attacker, InstanceVars.DamageAmount
-- (a fifth of a stack's damage, set by CharScriptDarius and DariusCleave) times the stack count, magic damage. The stack counter over the
-- target follows the count (darius_hemo_counter_0N, the minion variant on a non-champion), as Twitch's DeadlyVenom_Internal does.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "DamageAmount", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "LastCount", SrcValue = 0 } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", BuffName = "DariusHemo", AttackerVar = "Attacker" }, SubBlocks = {
    { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "DariusHemo", DestVar = "Count" } },
    { Function = BBIf, Params = { Src1Var = "Count", Src2VarTable = "InstanceVars", Src2Var = "LastCount", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Count", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_01.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_01minion.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        } },
      } },
      { Function = BBIf, Params = { Src1Var = "Count", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_02.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_02minion.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        } },
      } },
      { Function = BBIf, Params = { Src1Var = "Count", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_03.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_03minion.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        } },
      } },
      { Function = BBIf, Params = { Src1Var = "Count", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_04.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_04minion.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        } },
      } },
      { Function = BBIf, Params = { Src1Var = "Count", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_05.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_05minion.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        } },
      } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "LastCount", SrcVar = "Count" } },
    } },
    { Function = BBExecutePeriodically, Params = { TrackTimeVarTable = "InstanceVars", TrackTimeVar = "LastTimeExecuted", ExecuteImmediately = false, TimeBetweenExecutions = 1 }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "DamageAmount", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Var = "Count", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "DamageToDeal" } },
      { Function = BBApplyDamage, Params = { TargetVar = "Owner", AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", Damage = 0, DamageVar = "DamageToDeal", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PERIODIC, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
}

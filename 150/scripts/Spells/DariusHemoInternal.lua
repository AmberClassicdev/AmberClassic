-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Hemorrhage's bleed on the target: a tick every 1.25 s while the target bears DariusHemo from the attacker and a last one when the
-- bleed ends, InstanceVars.DamageAmount (a quarter of a stack's damage, set by CharScriptDarius and DariusCleave) times the stack
-- count, magic damage. Riot's 1.0.0.150/151 replays: 4 equal ticks for one application (about 1.6-1.8, 2.9-3.1 and 4.2-4.4 s after the
-- BuffAdd, the fourth when the 5.1 s buff ends, 5.2-5.3 s), 1.3 s apart on the wire; a stack added later raises the next ticks and
-- does not move the clock. The clock runs from the first application (BUFF_RENEW_EXISTING keeps the InstanceVars). The stack counter over the
-- target follows the count (darius_hemo_counter_0N, the minion variant on a non-champion), as Twitch's DeadlyVenom_Internal does.
-- The effects are the ones the 150 script DariusHemoVisual preloads. On a champion: the counter on the chest bone and the bleed trail
-- of the count (darius_hemo_bleed_trail_only1..4, only6 at five stacks: the client has no only5); five stacks add
-- darius_hemo_bleed_indicator_hit and darius_passive_overhead_max_stack. Which effect goes with which count and the chest bone are
-- the RiotZed 4.17 kit's reading of 4.17 games; the minion counter stays on the unit (no bone named).
-- The counter and the trail change with the hit that adds the stack (replays: 0 to 0.03 s after Decimate's cast answer, 292 of 308), not on the
-- bearer's next pass: the buff is added with TickRate 0.03 (every step), and the 1.3 s between ticks is written as such.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "DamageAmount", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "LastCount", SrcValue = 0 } },
  -- Choice without a source for the mechanism: Riot's first tick comes 1.6-1.8 s after the BuffAdd (not 1.25-1.3), so the clock starts
  -- 0.4 s after the activation; with it one application gives three ticks in the 5.1 s and the last at the end, as Riot.
  { Function = BBGetTime, Params = { DestVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Value = 0.4, MathOp = MO_ADD, DestVarTable = "InstanceVars", DestVar = "LastTimeExecuted" } },
}
OnBuffDeactivateBuildingBlocks = {
  -- The tick at the end: the count of the last update (the DariusHemo stacks may be gone already).
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "LastCount", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "DamageAmount", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Var = "LastCount", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "DamageToDeal" } },
      { Function = BBApplyDamage, Params = { TargetVar = "Owner", AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", Damage = 0, DamageVar = "DamageToDeal", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PERIODIC, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    } },
  } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Indicator", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Overhead", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", BuffName = "DariusHemo", AttackerVar = "Attacker" }, SubBlocks = {
    { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "DariusHemo", DestVar = "Count" } },
    { Function = BBIf, Params = { Src1Var = "Count", Src2VarTable = "InstanceVars", Src2Var = "LastCount", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars" } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Indicator", EffectIDVarTable = "InstanceVars" } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Overhead", EffectIDVarTable = "InstanceVars" } },
      { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
      { Function = BBIf, Params = { Src1Var = "Count", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_01.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "root", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_bleed_trail_only1.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_01minion.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "root", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        } },
      } },
      { Function = BBIf, Params = { Src1Var = "Count", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_02.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "root", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_bleed_trail_only2.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_02minion.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "root", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        } },
      } },
      { Function = BBIf, Params = { Src1Var = "Count", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_03.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "root", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_bleed_trail_only3.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_03minion.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "root", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        } },
      } },
      { Function = BBIf, Params = { Src1Var = "Count", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_04.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "root", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_bleed_trail_only4.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_04minion.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "root", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        } },
      } },
      { Function = BBIf, Params = { Src1Var = "Count", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_05.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "root", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_bleed_trail_only6.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars" } },
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_bleed_indicator_hit.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Indicator", EffectIDVarTable = "InstanceVars" } },
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_passive_overhead_max_stack.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Overhead", EffectIDVarTable = "InstanceVars" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "darius_hemo_counter_05minion.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "root", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
        } },
      } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "LastCount", SrcVar = "Count" } },
    } },
    { Function = BBExecutePeriodically, Params = { TrackTimeVarTable = "InstanceVars", TrackTimeVar = "LastTimeExecuted", ExecuteImmediately = false, TimeBetweenExecutions = 1.3 }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "DamageAmount", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Var = "Count", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "DamageToDeal" } },
      { Function = BBApplyDamage, Params = { TargetVar = "Owner", AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", Damage = 0, DamageVar = "DamageToDeal", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PERIODIC, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
}

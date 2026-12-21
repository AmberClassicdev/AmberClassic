-- Nautilus, Depth Charge: the charge (see NautilusGrandLine.lua). NOT RETAIL: written for Amberline.
-- On the TestCubeRender spawned under Nautilus (Owner = the charge, Attacker = Nautilus), every 0.05 s until it reaches its target:
-- - it chases the target, the follow order given again every 0.25 s at the speed of the moment, 275 + 400 t + 100 t^2 after t seconds
--   (Reconstruction: the release notes say only that the charge "picks up speed as it travels"; this law gives 275, 381, 500 and 631
--   at 0, 0.25, 0.5 and 0.75 s, close to the four follow dashes of Riot's server, 275, 379, 496 and 625, RiotZed
--   kit.nautilus.r-traffic; the 0.25 s cadence is chosen to match those steps, Riot's own is not recorded);
-- - every 0.25 s, from its spawn, it leaves Nautilus_R_sequence_impact.troy and its _02 twin where it is, bound to nothing (the same
--   traffic; the AstroNautilus pair for skin 3, preloaded by the 150 stub). Riot's 151 replay 079770ba (3 casts): one pair at the end
--   of the cast, then one every 0.20-0.26 s, the last one with the eruption (was every 0.1 s here: far too many, the owner 20/12);
-- - each enemy within 125 of it (the spell's LineWidth), other than the target, is hit once (NautilusGrandLineHit);
-- - within 100 of the target (choice: about a champion's size) at one of those 0.25 s steps, it erupts: Nautilus_R_tar_impact.troy on the ground under the target
--   (unbound, as on Riot's server), Effect2 + Coefficient2 * AP magic damage, NautilusKnockUp for Effect5 seconds.
-- The charge gives up if the target dies or after 5 s (the buff's duration, choice); it then dies with its buff.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Level", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Prey", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Start", SrcVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Done", SrcValue = 0 } },
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "NautilusSkin" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "NautilusSkin", SrcVar = "NautilusSkin" } },
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Done", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Prey", SrcVar = "Prey", SrcVarTable = "InstanceVars" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Level", SrcVar = "Level", SrcVarTable = "InstanceVars" } },
    { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
    { Function = BBIf, Params = { Src1Var = "Prey", CompareOp = CO_IS_DEAD }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Done", SrcValue = 1 } },
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Done", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Start", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "T" } },
    { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.25, TrackTimeVar = "LastFollow", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = true }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "T", Src1Value = 0, Src2Var = "T", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "T2" } },
      { Function = BBMath, Params = { Src1Var = "T2", Src1Value = 0, Src2Value = 100, MathOp = MO_MULTIPLY, DestVar = "Gain2" } },
      { Function = BBMath, Params = { Src1Var = "T", Src1Value = 0, Src2Value = 400, MathOp = MO_MULTIPLY, DestVar = "Gain1" } },
      { Function = BBMath, Params = { Src1Var = "Gain1", Src1Value = 0, Src2Var = "Gain2", Src2Value = 0, MathOp = MO_ADD, DestVar = "Speed" } },
      { Function = BBMath, Params = { Src1Var = "Speed", Src1Value = 0, Src2Value = 275, MathOp = MO_ADD, DestVar = "Speed" } },
      { Function = BBMoveToUnit, Params = { UnitVar = "Owner", TargetVar = "Prey", Speed = 0, SpeedVar = "Speed", Gravity = 0, MoveBackBy = 0, MaxTrackDistance = 1500, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER } },
    } },
    { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Here" } },
    { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.25, TrackTimeVar = "LastBurst", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = true }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "NautilusSkin", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_astro_r_sequence_impact.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
          { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_astro_r_sequence_impact_02.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_R_sequence_impact.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
          { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_R_sequence_impact_02.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
        } },
      { Function = BBDistanceBetweenObjects, Params = { DestVar = "Gap", ObjectVar1 = "Owner", ObjectVar2 = "Prey" } },
      { Function = BBIf, Params = { Src1Var = "Gap", Value2 = 100, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Done", SrcValue = 1 } },
        { Function = BBGetUnitPosition, Params = { UnitVar = "Prey", PositionVar = "Here" } },
        { Function = BBIf, Params = { Src1Var = "NautilusSkin", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_astro_r_tar_impact.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_R_tar_impact.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
        } },
        { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "NautilusGrandLine", Effect = 2, LevelVar = "Level" } },
        { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "NautilusGrandLine", DataField = "Coefficient2" } },
        { Function = BBBreakSpellShields, Params = { TargetVar = "Prey" } },
        { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Prey", Damage = 0,
            DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
            SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
        { Function = BBGetSpellEffect, Params = { DestVar = "Stun", SpellName = "NautilusGrandLine", Effect = 5, LevelVar = "Level" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Prey", AttackerVar = "Attacker", BuffName = "NautilusKnockUp",
            BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
            DurationVar = "Stun", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = true, IsHiddenOnClient = false } },
      -- Riot's server added Stun beside it, same frame and duration (replay 079770ba, 3 of 3; 0.9 s on a target with tenacity for both).
      { Function = BBApplyStun, Params = { AttackerVar = "Attacker", TargetVar = "Prey", Duration = 0, DurationVar = "Stun" } },
        { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
      } },
    } },
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "Owner", Range = 125, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Unit", Src2Var = "Prey", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBGetBuffCountFromCaster, Params = { DestVar = "Count", TargetVar = "Unit", CasterVar = "Attacker", BuffName = "NautilusGrandLineHit" } },
        { Function = BBIf, Params = { Src1Var = "Count", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Level", SrcVar = "Level" } },
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Attacker", BuffName = "NautilusGrandLineHit",
              BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
              Duration = 5, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
        } },
      } },
    } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Prey", SrcVar = "Prey", SrcVarTable = "InstanceVars" } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Prey", AttackerVar = "Attacker", BuffName = "NautilusGrandLineTarget", ResetDuration = 0 } },
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBSetStatus, Params = { Status = SetInvulnerable, TargetVar = "Owner", SrcValue = false } },
    { Function = BBApplyDamage, Params = { TargetVar = "Owner", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 10000, DamageType = TRUE_DAMAGE, SourceDamageType = DAMAGESOURCE_INTERNALRAW, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  } },
}

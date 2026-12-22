-- Nautilus, Depth Charge: the charge (see NautilusGrandLine.lua). NOT RETAIL: written for Amberline.
-- On the TestCubeRender spawned 350 in front of Nautilus (Owner = the charge, Attacker = Nautilus). Read on the 25 casts of Riot's 1.0.0.151 and
-- 152 replays 079770ba and 432f12ba; everything happens on the server's update pass, about every 0.26 s:
-- - it chases the target from its spawn at 275; pass n gives the follow order again at 379.2, 495.8, 625.0, 766.7, 920.8, 1087.5, 1266.7,
--   1458.3, which is 275 + 104.1667 n + 6.25 n (n - 1), the same steps in every cast (the 0x61 of the charge);
-- - each enemy around it, other than the target, is hit once (NautilusGrandLineHit). The furthest of the 23 measured was 208 from it, centre
--   to centre: 210 here. The upper bound is not known, a unit that is left alone sends nothing;
-- - it leaves Nautilus_R_sequence_impact.troy and its _02 twin where it is, bound to nothing (the AstroNautilus pair for skin 3, preloaded by
--   the 150 stub);
-- - when its centre is within 130 of the target's (25 arrivals, 0 to 128 away; both bodies' radii make 130) it erupts instead: the pair twice,
--   aimed at the target, then a third Nautilus_R_sequence_impact.troy and Nautilus_R_tar_impact.troy under the target; Effect2 +
--   Coefficient2 * AP magic damage, NautilusKnockUp and Stun for Effect5 seconds; the enemies around the target that it had not hit are
--   thrown away from it (NautilusKnockAway, Effect1 + Coefficient * AP; 5 measured, 177 to 267 from the target: 270 here).
-- The charge gives up if the target dies or after 5 s (the buff's duration, choice); it then dies with its buff.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Level", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Prey", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Passes", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Done", SrcValue = 0 } },
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "NautilusSkin" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "NautilusSkin", SrcVar = "NautilusSkin" } },
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "Prey", SrcVar = "Prey", SrcVarTable = "InstanceVars" } },
  { Function = BBMoveToUnit, Params = { UnitVar = "Owner", TargetVar = "Prey", Speed = 275, Gravity = 0, MoveBackBy = 0, MaxTrackDistance = 1500, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER } },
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
    { Function = BBMath, Params = { Src1Var = "Passes", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVar = "Passes", DestVarTable = "InstanceVars" } },
    { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Here" } },
    { Function = BBGetUnitPosition, Params = { UnitVar = "Prey", PositionVar = "PreyPos" } },
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "Owner", Range = 210, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Unit", Src2Var = "Prey", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBGetBuffCountFromCaster, Params = { DestVar = "Count", TargetVar = "Unit", CasterVar = "Attacker", BuffName = "NautilusGrandLineHit" } },
        { Function = BBIf, Params = { Src1Var = "Count", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Level", SrcVar = "Level" } },
          { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Away", SrcValue = 0 } },
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Attacker", BuffName = "NautilusGrandLineHit",
              BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
              Duration = 5, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
        } },
      } },
    } },
    { Function = BBDistanceBetweenPoints, Params = { DestVar = "Gap", Point1Var = "Here", Point2Var = "PreyPos" } },
    { Function = BBIf, Params = { Src1Var = "Gap", Value2 = 130, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Done", SrcValue = 1 } },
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
      { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "Prey", Range = 270, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Unit", Src2Var = "Prey", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
          { Function = BBGetBuffCountFromCaster, Params = { DestVar = "Count", TargetVar = "Unit", CasterVar = "Attacker", BuffName = "NautilusGrandLineHit" } },
          { Function = BBIf, Params = { Src1Var = "Count", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
            { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Level", SrcVar = "Level" } },
            { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Away", SrcValue = 1 } },
            { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Center", SrcVar = "PreyPos" } },
            { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Attacker", BuffName = "NautilusGrandLineHit",
                BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
                Duration = 5, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
          } },
        } },
      } },
      { Function = BBIf, Params = { Src1Var = "NautilusSkin", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_astro_r_sequence_impact.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", TargetPosVar = "PreyPos", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_astro_r_sequence_impact_02.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", TargetPosVar = "PreyPos", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_astro_r_sequence_impact.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", TargetPosVar = "PreyPos", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_astro_r_sequence_impact_02.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", TargetPosVar = "PreyPos", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_astro_r_sequence_impact.troy", BindObjectVar = "Nothing", PosVar = "PreyPos", TargetObjectVar = "Owner", TargetPosVar = "PreyPos", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_astro_r_tar_impact.troy", BindObjectVar = "Nothing", PosVar = "PreyPos", TargetObjectVar = "Nothing", TargetPosVar = "PreyPos", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_R_sequence_impact.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", TargetPosVar = "PreyPos", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_R_sequence_impact_02.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", TargetPosVar = "PreyPos", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_R_sequence_impact.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", TargetPosVar = "PreyPos", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_R_sequence_impact_02.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", TargetPosVar = "PreyPos", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_R_sequence_impact.troy", BindObjectVar = "Nothing", PosVar = "PreyPos", TargetObjectVar = "Owner", TargetPosVar = "PreyPos", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_R_tar_impact.troy", BindObjectVar = "Nothing", PosVar = "PreyPos", TargetObjectVar = "Nothing", TargetPosVar = "PreyPos", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "NautilusSkin", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_astro_r_sequence_impact.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_astro_r_sequence_impact_02.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_R_sequence_impact.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_R_sequence_impact_02.troy", BindObjectVar = "Nothing", PosVar = "Here", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
      { Function = BBMath, Params = { Src1Var = "Passes", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, MathOp = MO_SUBTRACT, DestVar = "Before" } },
      { Function = BBMath, Params = { Src1Var = "Before", Src1Value = 0, Src2Var = "Passes", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Gain2" } },
      { Function = BBMath, Params = { Src1Var = "Gain2", Src1Value = 0, Src2Value = 6.25, MathOp = MO_MULTIPLY, DestVar = "Gain2" } },
      { Function = BBMath, Params = { Src1Var = "Passes", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 104.1667, MathOp = MO_MULTIPLY, DestVar = "Gain1" } },
      { Function = BBMath, Params = { Src1Var = "Gain1", Src1Value = 0, Src2Var = "Gain2", Src2Value = 0, MathOp = MO_ADD, DestVar = "Speed" } },
      { Function = BBMath, Params = { Src1Var = "Speed", Src1Value = 0, Src2Value = 275, MathOp = MO_ADD, DestVar = "Speed" } },
      { Function = BBMoveToUnit, Params = { UnitVar = "Owner", TargetVar = "Prey", Speed = 0, SpeedVar = "Speed", Gravity = 0, MoveBackBy = 0, MaxTrackDistance = 1500, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER } },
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

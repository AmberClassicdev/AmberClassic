-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Blade Waltz in progress (see FioraDance): the strikes and the locks.
-- Each strike plays its clip of the 150 animation file, Spell4a to Spell4e in order (with five strikes; FioraDanceStrike's record names
-- Spell4a, and the RiotZed 4.17 kit saw Spell4b to Spell4e played for the second to fifth). The original cast FioraDanceStrike
-- (ExtraSpell2) for each strike; here the strikes stay in this buff and only the clips are played.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Strikes", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Damage", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Repeat", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "First", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Range", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanCast, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "Victim", SrcVar = "First", SrcVarTable = "InstanceVars" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Victim", PositionVar = "VictimPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "VictimPos" } },
  { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "VictimPos", DestVar = "Reach" } },
  { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 50, MathOp = MO_SUBTRACT, DestVar = "Reach" } },
  { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Reach" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Reach", OffsetAngle = 0, PositionVar = "StrikePos" } },
  { Function = BBTeleportToPosition, Params = { OwnerVar = "Owner", CastPositionName = "StrikePos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "VictimPos" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Damage", SrcVar = "Damage", SrcVarTable = "InstanceVars" } },
  { Function = BBIfHasBuff, Params = { OwnerVar = "Victim", BuffName = "FioraDanceTarget", AttackerVar = "Owner" }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "Repeat", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Damage" } },
  } },
  { Function = BBApplyDamage, Params = { TargetVar = "Victim", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_ATTACK, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "fiora_dance_tar.troy", BindObjectVar = "Victim", TargetObjectVar = "Victim", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Victim", AttackerVar = "Owner", BuffName = "FioraDanceTarget", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
  { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Strikes", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4a", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Strikes", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4b", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Strikes", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4c", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Strikes", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4d", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Strikes", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4e", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBMath, Params = { Src1Var = "Strikes", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, MathOp = MO_SUBTRACT, DestVarTable = "InstanceVars", DestVar = "Strikes" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Struck", SrcValue = true } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanCast, TargetVar = "Owner", SrcValue = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanCast, TargetVar = "Owner", SrcValue = true } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TrackTimeVarTable = "InstanceVars", TrackTimeVar = "LastStrike", ExecuteImmediately = false, TimeBetweenExecutions = 0.4 }, SubBlocks = {
    { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Strikes", Value2 = 0, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Struck", SrcValue = false } },
      { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Strikes", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "First", SrcVar = "First", SrcVarTable = "InstanceVars" } },
        { Function = BBIf, Params = { Src1Var = "First", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
          { Function = BBDistanceBetweenObjects, Params = { ObjectVar1 = "Owner", ObjectVar2 = "First", DestVar = "FirstGap" } },
          { Function = BBIf, Params = { Src1Var = "FirstGap", Value2 = 800, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
            { Function = BBSetVarInTable, Params = { DestVar = "Victim", SrcVar = "First" } },
            { Function = BBGetUnitPosition, Params = { UnitVar = "Victim", PositionVar = "VictimPos" } },
            { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "VictimPos" } },
            { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "VictimPos", DestVar = "Reach" } },
            { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 50, MathOp = MO_SUBTRACT, DestVar = "Reach" } },
            { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Reach" } },
            { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Reach", OffsetAngle = 0, PositionVar = "StrikePos" } },
            { Function = BBTeleportToPosition, Params = { OwnerVar = "Owner", CastPositionName = "StrikePos" } },
            { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "VictimPos" } },
            { Function = BBSetVarInTable, Params = { DestVar = "Damage", SrcVar = "Damage", SrcVarTable = "InstanceVars" } },
            { Function = BBIfHasBuff, Params = { OwnerVar = "Victim", BuffName = "FioraDanceTarget", AttackerVar = "Owner" }, SubBlocks = {
              { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "Repeat", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Damage" } },
            } },
            { Function = BBApplyDamage, Params = { TargetVar = "Victim", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_ATTACK, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
            { Function = BBSpellEffectCreate, Params = { EffectName = "fiora_dance_tar.troy", BindObjectVar = "Victim", TargetObjectVar = "Victim", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
            { Function = BBSpellBuffAdd, Params = { TargetVar = "Victim", AttackerVar = "Owner", BuffName = "FioraDanceTarget", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
            { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Strikes", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4a", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Strikes", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4b", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Strikes", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4c", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Strikes", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4d", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Strikes", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4e", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBMath, Params = { Src1Var = "Strikes", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, MathOp = MO_SUBTRACT, DestVarTable = "InstanceVars", DestVar = "Strikes" } },
            { Function = BBSetVarInTable, Params = { DestVar = "Struck", SrcValue = true } },
          } },
        } },
      } },
      { Function = BBIf, Params = { Src1Var = "Struck", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBForEachUnitInTargetAreaRandom, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Range", RangeVarTable = "InstanceVars", Flags = "AffectEnemies AffectHeroes ", IteratorVar = "Victim", MaximumUnitsToPick = 1 }, SubBlocks = {
          { Function = BBGetUnitPosition, Params = { UnitVar = "Victim", PositionVar = "VictimPos" } },
          { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "VictimPos" } },
          { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "VictimPos", DestVar = "Reach" } },
          { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 50, MathOp = MO_SUBTRACT, DestVar = "Reach" } },
          { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Reach" } },
          { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Reach", OffsetAngle = 0, PositionVar = "StrikePos" } },
          { Function = BBTeleportToPosition, Params = { OwnerVar = "Owner", CastPositionName = "StrikePos" } },
          { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "VictimPos" } },
          { Function = BBSetVarInTable, Params = { DestVar = "Damage", SrcVar = "Damage", SrcVarTable = "InstanceVars" } },
          { Function = BBIfHasBuff, Params = { OwnerVar = "Victim", BuffName = "FioraDanceTarget", AttackerVar = "Owner" }, SubBlocks = {
            { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "Repeat", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Damage" } },
          } },
          { Function = BBApplyDamage, Params = { TargetVar = "Victim", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_ATTACK, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
          { Function = BBSpellEffectCreate, Params = { EffectName = "fiora_dance_tar.troy", BindObjectVar = "Victim", TargetObjectVar = "Victim", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Victim", AttackerVar = "Owner", BuffName = "FioraDanceTarget", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
          { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Strikes", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4a", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Strikes", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4b", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Strikes", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4c", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Strikes", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4d", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "Strikes", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4e", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBMath, Params = { Src1Var = "Strikes", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, MathOp = MO_SUBTRACT, DestVarTable = "InstanceVars", DestVar = "Strikes" } },
          { Function = BBSetVarInTable, Params = { DestVar = "Struck", SrcValue = true } },
        } },
        { Function = BBIf, Params = { Src1Var = "Struck", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
        } },
      } },
    } },
  } },
}

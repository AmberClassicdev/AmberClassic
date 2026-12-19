-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Venomous Bite's lunge (see EliseSpiderQCast); the target is the buff's caster. The bite lands at the end of the dash.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "TargetPos", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Damage", RequiredVarTable = "InstanceVars" } },
  { Function = BBDistanceBetweenObjects, Params = { ObjectVar1 = "Owner", ObjectVar2 = "Attacker", DestVar = "Gap" } },
  { Function = BBIf, Params = { Src1Var = "Gap", Value2 = 65, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Close", SrcValue = 1 } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Close", SrcValue = 0 } },
    { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "TargetPos", TargetVarTable = "InstanceVars", Speed = 1200, Gravity = 10, IdealDistance = 0, MoveBackBy = 65, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION } },
  } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 2500, Flags = "AffectFriends AffectMinions NotAffectSelf ", IteratorVar = "Pet" }, SubBlocks = {
    { Function = BBIfHasBuff, Params = { OwnerVar = "Pet", BuffName = "EliseSpiderling", AttackerVar = "Owner" }, SubBlocks = {
      { Function = BBMove, Params = { UnitVar = "Pet", TargetVar = "TargetPos", TargetVarTable = "InstanceVars", Speed = 1200, Gravity = 10, IdealDistance = 0, MoveBackBy = 65, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION } },
    } },
  } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Close", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
}
BuffOnMoveEndBuildingBlocks = {
  { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Caster" } },
  { Function = BBIf, Params = { Src1Var = "Caster", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBBreakSpellShields, Params = { TargetVar = "Caster" } },
    { Function = BBApplyDamage, Params = { TargetVar = "Caster", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "Damage", DamageVarTable = "InstanceVars", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spider_Q_tar.troy", BindObjectVar = "Caster", TargetObjectVar = "Caster", BoneName = "C_BUFFBONE_GLB_CENTER_LOC", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
}

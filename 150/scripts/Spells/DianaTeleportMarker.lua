-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Lunar Rush's dash (see DianaTeleport); the target is the buff's caster.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "TargetPos", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Distance", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "DashSpeed", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Damage", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { Status = SetGhosted, TargetVar = "Owner", SrcValue = true } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "TargetPos", TargetVarTable = "InstanceVars", Speed = 0, SpeedVar = "DashSpeed", SpeedVarTable = "InstanceVars", Gravity = 0, IdealDistance = 0, IdealDistanceVar = "Distance", IdealDistanceVarTable = "InstanceVars", MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { Status = SetGhosted, TargetVar = "Owner", SrcValue = false } },
}
BuffOnMoveEndBuildingBlocks = {
  { Function = BBSpellBuffClear, Params = { TargetVar = "Owner", BuffName = "DianaTeleportMarker" } },
}
BuffOnMoveSuccessBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Caster" } },
  { Function = BBBreakSpellShields, Params = { TargetVar = "Caster" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "diana_r_tar.troy", BindObjectVar = "Caster", TargetObjectVar = "Caster", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBApplyDamage, Params = { TargetVar = "Caster", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "Damage", DamageVarTable = "InstanceVars", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBIfHasBuff, Params = { OwnerVar = "Caster", BuffName = "DianaMoonlight", AttackerVar = "Owner" }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "diana_r_teleport_success.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 3, Src = 0, BroadcastEvent = false } },
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 25000, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "DianaMoonlight", ResetDuration = 0 } },
    } },
  } },
}

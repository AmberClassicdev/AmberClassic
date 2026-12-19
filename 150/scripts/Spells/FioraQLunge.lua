-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Lunge's dash (see FioraQ); the target is the buff's caster.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "TargetPos", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "DashSpeed", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Damage", RequiredVarTable = "InstanceVars" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "fioraqlunge_dashtrail.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars" } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "TargetPos", TargetVarTable = "InstanceVars", Speed = 0, SpeedVar = "DashSpeed", SpeedVarTable = "InstanceVars", Gravity = 0, IdealDistance = 0, MoveBackBy = 75, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars" } },
}
BuffOnMoveEndBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Caster" } },
  { Function = BBIf, Params = { Src1Var = "Caster", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBDistanceBetweenObjects, Params = { ObjectVar1 = "Owner", ObjectVar2 = "Caster", DestVar = "Gap" } },
    { Function = BBIf, Params = { Src1Var = "Gap", Value2 = 250, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBBreakSpellShields, Params = { TargetVar = "Caster" } },
      { Function = BBApplyDamage, Params = { TargetVar = "Caster", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "Damage", DamageVarTable = "InstanceVars", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "FioraQLunge_tar.troy", BindObjectVar = "Caster", TargetObjectVar = "Caster", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      { Function = BBSetVarInTable, Params = { DestVar = "Target", SrcVar = "Caster" } },
      { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "HotMax", SrcValue = 4 } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "FioraDuelistHot", DestVar = "HotMax" } },
        { Function = BBMath, Params = { Src1Var = "HotMax", Src1Value = 0, Src2Value = 1, MathOp = MO_MAX, DestVar = "HotMax" } },
      } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraDuelistHot", BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_CombatEnchancer, Duration = 6, MaxStack = 0, MaxStackVar = "HotMax", NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", BuffName = "FioraFlurry", AttackerVar = "Owner" }, SubBlocks = {
        { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "FlurryLevel" } },
        { Function = BBGetSpellEffect, Params = { DestVar = "MSDuration", Effect = 4, SpellName = "FioraFlurry", LevelVar = "FlurryLevel" } },
        { Function = BBGetSpellEffect, Params = { DestVar = "MaxStacks", Effect = 5, SpellName = "FioraFlurry", LevelVar = "FlurryLevel" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraFlurryDummy", BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_Haste, Duration = 0, DurationVar = "MSDuration", MaxStack = 0, MaxStackVar = "MaxStacks", NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      } },
    } },
  } },
  { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
}

-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Lunge's dash (see FioraQ); the target is the buff's caster.
-- The 150 FioraQLunge is Irelia's Bladesurge dash renamed (the stub still says BuffName "IreliaGatotsuDash", the record has its icon), so
-- the dash is played as the 1.0.0.132 script IreliaGatotsuDash plays it: the Spell1 clip locked for the dash and released when it ends,
-- Fiora ghosted meanwhile, and the hit effect shown by a short buff on the target (FioraQLungeParticle, which preloads
-- fioraqlunge_tar.troy). Bladesurge's clip speed (ScaleTime 0.5) is Irelia's and is not copied.
-- The clip as Riot's 1.0.0.150/151 servers play it (80 of 80 Lunges): flags 0 (blended, not locked) over 0.4 s, and no animation stop when the
-- dash ends (0 of 80). Before 20 December 2026 it was locked at its own speed and cut by the unlock's stop at the landing.
-- Where she lands: 60 short of the target's centre, across any wall. When that point is itself a wall or a building, Riot's servers put her on
-- the target's centre (5 Lunges in 4 replays of 1.0.0.152, 0 to 2 units from it, 3 of them through a wall); the others ended 60 short, even
-- 1.4 units from a wall. Before, she fell back to the last floor on her own side and stopped at the wall.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "TargetPos", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "DashSpeed", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Distance", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Damage", RequiredVarTable = "InstanceVars" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "fioraqlunge_dashtrail.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars" } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "TargetPos", TargetVarTable = "InstanceVars", Speed = 0, SpeedVar = "DashSpeed", SpeedVarTable = "InstanceVars", Gravity = 0, IdealDistance = 0, IdealDistanceVar = "Distance", IdealDistanceVarTable = "InstanceVars", MoveBackBy = 60, Riot150TargetWhenBlocked = true, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION } },
  { Function = BBPlayAnimation, Params = { AnimationName = "spell1", ScaleTime = 0.4, TargetVar = "Owner", Loop = false, Blend = true, Lock = false } },
  { Function = BBSetStatus, Params = { Status = SetGhosted, TargetVar = "Owner", SrcValue = true } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { Status = SetGhosted, TargetVar = "Owner", SrcValue = false } },
}
BuffOnMoveEndBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Caster" } },
  { Function = BBIf, Params = { Src1Var = "Caster", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBDistanceBetweenObjects, Params = { ObjectVar1 = "Owner", ObjectVar2 = "Caster", DestVar = "Gap" } },
    { Function = BBIf, Params = { Src1Var = "Gap", Value2 = 250, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBBreakSpellShields, Params = { TargetVar = "Caster" } },
      { Function = BBApplyDamage, Params = { TargetVar = "Caster", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "Damage", DamageVarTable = "InstanceVars", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Caster", AttackerVar = "Owner", BuffName = "FioraQLungeParticle", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 0.1, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      { Function = BBSetVarInTable, Params = { DestVar = "Target", SrcVar = "Caster" } },
      { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "HotMax", SrcValue = 4 } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "FioraDuelistHot", DestVar = "HotMax" } },
        { Function = BBMath, Params = { Src1Var = "HotMax", Src1Value = 0, Src2Value = 1, MathOp = MO_MAX, DestVar = "HotMax" } },
      } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraDuelistHot", BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_CombatEnchancer, Duration = 6, MaxStack = 0, MaxStackVar = "HotMax", NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraDuelistHotParticle", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 6, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "FioraDuelistHot", DestVar = "HotCount" } },
      { Function = BBIf, Params = { Src1Var = "HotCount", Value2 = 2, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraDuelistHotParticle2", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 6, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      } },
      { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", BuffName = "FioraFlurry", AttackerVar = "Owner" }, SubBlocks = {
        { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "FlurryLevel" } },
        { Function = BBGetSpellEffect, Params = { DestVar = "MSDuration", Effect = 4, SpellName = "FioraFlurry", LevelVar = "FlurryLevel" } },
        { Function = BBGetSpellEffect, Params = { DestVar = "MaxStacks", Effect = 5, SpellName = "FioraFlurry", LevelVar = "FlurryLevel" } },
        -- Riot typed it BUFF_CombatEnchancer, not BUFF_Haste (1.0.0.151 replays, every add).
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraFlurryDummy", BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_CombatEnchancer, Duration = 0, DurationVar = "MSDuration", MaxStack = 0, MaxStackVar = "MaxStacks", NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      } },
    } },
  } },
  { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
}

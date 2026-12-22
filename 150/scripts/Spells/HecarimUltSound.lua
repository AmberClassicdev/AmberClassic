-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Onslaught of Shadows' charge (see HecarimUlt): the move, then the shockwave where it ends. The shockwave adds Flee (BUFF_Flee, new in
-- 1.0.0.150: "causing nearby enemies to flee from Hecarim", game_spell_tooltip_HecarimUlt; Flee.luaobj is the "Terrify" buff with
-- globalterrify.troy), not the wandering Fear: the unit's AI script runs it straight away from Hecarim (OnFleeBegin, MakeFleePoint).
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Landing", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "WaveDamage", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "FearDuration", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { Status = SetGhosted, TargetVar = "Owner", SrcValue = true } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "Landing", TargetVarTable = "InstanceVars", Speed = 1100, Gravity = 0, IdealDistance = 0, MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Run", OwnerVar = "Owner" } },
  { Function = BBSetStatus, Params = { Status = SetGhosted, TargetVar = "Owner", SrcValue = false } },
}
BuffOnMoveEndBuildingBlocks = {
  -- Riot's server played the upper-body landing clip with the shockwave (1.0.0.151 spectator replays: Spell4b_Upperbody at the impact,
  -- 26 of 41 charges; the 150 blend file has it).
  -- Blend false: Riot's 150/151 servers send this clip with the flags 0x80 (Spell1_Upperbody 901 of 901, Spell4b_Upperbody 50 of 50 in the replays).
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell4b_Upperbody", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "hecarim_r_impact.troy", BindObjectVar = "Owner", PosVar = "Owner", BoneName = "L_Hand", TargetBoneName = "L_Hand", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 300, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
    { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
    { Function = BBApplyDamage, Params = { TargetVar = "Unit", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "WaveDamage", DamageVarTable = "InstanceVars", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "Flee", BuffAddType = BUFF_RENEW_EXISTING, StacksExclusive = true, BuffType = BUFF_Flee, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "FearDuration", DurationVarTable = "InstanceVars", TickRate = 0, CanMitigateDuration = true } },
  } },
  { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
}

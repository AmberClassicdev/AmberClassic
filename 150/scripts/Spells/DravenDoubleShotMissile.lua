-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Stand Aside's axes: damage and slow from DravenDoubleShot (CharVars), then the knock aside: the unit is pushed 170 straight away from the
-- line of the throw, to the side it stands on, in 0.35 s with a gravity of 10. Riot's servers (1.0.0.150/151 replays, Draven unchanged in
-- 151) sent it so: length 168 to 171, speed 481 to 489, square to the cast's line whatever the unit's distance to it. The 150 over
-- 0.25 s, flat, along Draven's facing at the hit, was the RiotZed 4.17 kit's.
-- During the push the unit holds DravenDoubleShot as a stun for 0.25 s: Riot's traffic (1.0.0.151 replays, Draven unchanged in 151) adds
-- it (type 5, 0.22 to 0.30 s, 235 of 235 hits) with each DravenDoubleShotMissile slow.
-- Soul Reaver Draven (skin 1) has his own impacts: the 150 client preloads draven_e_tar_shadow in this stub beside the base ones and ships the files, drawn
-- with the skin's own textures. Riot's 1.0.0.148 replay with the skin shows them.
TargetExecuteBuildingBlocks = {
  { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
  { Function = BBApplyDamage, Params = { TargetVar = "Target", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "EDamage", DamageVarTable = "CharVars", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "DravenSkin" } },
  { Function = BBIf, Params = { Src1Var = "DravenSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "draven_e_tar_shadow.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "draven_e_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "MoveSpeedMod", SrcVar = "ESlow", SrcVarTable = "CharVars" } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "DravenDoubleShotMissile", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Slow, Duration = 0, DurationVar = "ESlowDuration", DurationVarTable = "CharVars", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "DravenDoubleShot", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Stun, Duration = 0.25, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Target", PointVar = "ESideOne", PointVarTable = "CharVars", DestVar = "ToOne" } },
    { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Target", PointVar = "ESideTwo", PointVarTable = "CharVars", DestVar = "ToTwo" } },
    { Function = BBIf, Params = { Src1Var = "ToOne", Src2Var = "ToTwo", CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBGetOffsetAngle, Params = { UnitVar = "Target", OffsetPointVar = "ESideOne", OffsetPointVarTable = "CharVars", OutputAngleVar = "Aside" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBGetOffsetAngle, Params = { UnitVar = "Target", OffsetPointVar = "ESideTwo", OffsetPointVarTable = "CharVars", OutputAngleVar = "Aside" } },
    } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Target", Distance = 170, OffsetAngle = 0, OffsetAngleVar = "Aside", PositionVar = "PushPos" } },
    -- The Dragon is not pushed (project owner, 29 December 2026): no replay shows this spell on it, but Riot never moves it (129 replays).
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Target", CasterVar = "Target", BuffName = "ResistantSkinDragon" }, SubBlocks = {
      { Function = BBMove, Params = { UnitVar = "Target", TargetVar = "PushPos", Speed = 486, Gravity = 10, IdealDistance = 170, MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = KEEP_CURRENT_FACING } },
    } },
  } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "MoveSpeedMod", RequiredVarTable = "InstanceVars" } },
}
-- The additive stat, added to the holder's own bonuses, not a multiplicative slow: Riot's replays (1.0.0.151, replicated speeds) leave
-- 0.801 to 0.81; a plain product with a Slow, where a multiplicative slow leaves the same share on everyone.
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "MoveSpeedMod", DeltaVarTable = "InstanceVars" } },
}

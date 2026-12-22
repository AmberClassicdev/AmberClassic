-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Stand Aside's axes: damage and slow from DravenDoubleShot (CharVars), then the knock aside: the unit is pushed 150 further from the
-- axes' path, over 0.25 s. The path is Draven's facing line (he faces the throw); the unit moves away from its foot on that line.
-- Reconstruction: the 150 distance and the time are the RiotZed 4.17 kit's; the release text says only "knocking aside"; a Draven who
-- turned before the axes struck pushes along his new facing.
-- During the push the unit holds DravenDoubleShot as a stun for 0.25 s: Riot's traffic (1.0.0.151 replays, Draven unchanged in 151) adds
-- it (type 5, 0.22 to 0.30 s, 235 of 235 hits) with each DravenDoubleShotMissile slow.
-- Soul Reaver Draven (skin 1) has his own impacts: the 150 client preloads draven_e_tar_shadow in this stub beside the base ones and ships the files, drawn
-- with the skin's own textures. No replay shows the skin: that the variant takes the base one's place, same bone, is a choice.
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
    { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
    { Function = BBGetOffsetAngle, Params = { UnitVar = "Owner", OffsetPointVar = "TargetPos", OutputAngleVar = "Angle" } },
    { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "TargetPos", DestVar = "Reach" } },
    { Function = BBMath, Params = { Src1Var = "Angle", Src1Value = 0, Src2Value = 0, MathOp = MO_COSINE, DestVar = "Cos" } },
    { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Var = "Cos", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Along" } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Along", OffsetAngle = 0, PositionVar = "OnLine" } },
    { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Target", PointVar = "OnLine", DestVar = "Gap" } },
    { Function = BBMath, Params = { Src1Var = "Gap", Src1Value = 0, Src2Value = 150, MathOp = MO_ADD, DestVar = "Gap" } },
    { Function = BBMoveAway, Params = { UnitVar = "Target", AwayFromVar = "OnLine", Distance = 0, DistanceVar = "Gap", Speed = 600, Gravity = 0, IdealDistance = 0, DistanceInner = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = KEEP_CURRENT_FACING } },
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

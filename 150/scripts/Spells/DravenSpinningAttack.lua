-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- A Spinning Axe in hand. Draven's next attack that hits a unit (not a structure) deals DravenSpinning's Effect2 (45/55/65/75/85)% of his
-- total attack damage more, physical, and Wicked Blades' bleed (DravenDot) even without a critical strike; one axe is spent. The axe
-- bounces off the target to where Draven stands, 75 units ahead of him (DravenSpinningReturn, 1.2 s in the air), and lies there 1.2 s
-- (DravenSpinningReturnCatch). Reconstruction: the landing point (RiotZed 4.17 puts it ahead of a moving Draven, at him when he stands;
-- the server has no "is moving" test, so a fixed 75 ahead) and the ground time are not from a 2012 source. The attack keeps the ordinary
-- attack missile (no DravenSpinningAttack missile override).
OnBuffActivateBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_buf.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "r_hand", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
}
BuffOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_AI }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
        { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 0, DestVar = "Level" } },
        { Function = BBGetSpellEffect, Params = { DestVar = "BonusPercent", Effect = 2, SpellName = "DravenSpinning", LevelVar = "Level" } },
        { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "TotalAD" } },
        { Function = BBMath, Params = { Src1Var = "TotalAD", Src1Value = 0, Src2Var = "BonusPercent", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
        { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "Bonus" } },
        { Function = BBMath, Params = { Src1Var = "DamageAmount", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVar = "DamageAmount" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
        { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "OwnerLevel" } },
        { Function = BBMath, Params = { Src1Var = "OwnerLevel", Src1Value = 0, Src2Value = 4, MathOp = MO_MULTIPLY, DestVar = "DotTotal" } },
        { Function = BBMath, Params = { Src1Var = "DotTotal", Src1Value = 0, Src2Value = 30, MathOp = MO_ADD, DestVar = "DotTotal" } },
        { Function = BBMath, Params = { Src1Var = "DotTotal", Src1Value = 0, Src2Value = 4, MathOp = MO_DIVIDE, DestVarTable = "NextBuffVars", DestVar = "TickDamage" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "DravenDot", BuffAddType = BUFF_STACKS_AND_OVERLAPS, BuffType = BUFF_Damage, Duration = 4.05, MaxStack = 20, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "draven_passive_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
        { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 75, OffsetAngle = 0, PositionVar = "LandPos" } },
        { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "LandPos", SrcVar = "LandPos" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenSpinningReturnCatch", BuffAddType = BUFF_STACKS_AND_OVERLAPS, BuffType = BUFF_Internal, Duration = 2.4, MaxStack = 10, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0.1, IsHiddenOnClient = true } },
        { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
        { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "LandPos", EndPosVar = "LandPos", OverrideCastPosVar = "TargetPos", OverrideCastPosition = true, SlotType = ExtraSlots, SlotNumber = 3, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
        { Function = BBSpellBuffRemoveStacks, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenSpinningAttack", NumStacks = 1 } },
      } },
    } },
  } },
}

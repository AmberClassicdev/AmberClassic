-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- A Spinning Axe in hand. Draven's next attack that hits a unit (not a structure) deals DravenSpinning's Effect2 (45/55/65/75/85)% of his
-- total attack damage more, physical, and Wicked Blades' bleed (DravenDot) even without a critical strike; one axe is spent. The axe
-- bounces off the target and lands after DravenSpinningReturn's MissileFixedTravelTime (1.2 s in the 150 data, the flight the client draws;
-- the wiki's "landing 2 seconds later" first appears on 5 December 2012 with no patch change to the axe) where Draven will be by then if he
-- keeps walking his path ("a location determined by Draven's current movement direction and speed", the same wiki text), or 75 units ahead
-- of him when he stands, and lies there 1.2 s (DravenSpinningReturnCatch). Reconstruction: the 75 ahead of a standing Draven (RiotZed 4.17)
-- and the ground time are not from a 2012 source.
-- The returning axe is DravenSpinningReturn (ExtraSpell4), a missile that homes on a unit (CastType 1): it flies from the unit struck to a
-- placemarker spawned on the landing point, the TestCubeRender and ExpirationTimer that the 150 DravenSpinningReturn file preloads.
-- The axes in hand are drawn by DravenPassive (spin clips, glow, attack missile).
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
        { Function = BBGetSpellEffect, Params = { DestVar = "Flight", Effect = 0, DataField = "MissileFixedTravelTime", SpellName = "DravenSpinningReturn" } },
        { Function = BBPredictUnitPosition, Params = { UnitVar = "Owner", Time = 0, TimeVar = "Flight", PositionVar = "LandPos", MovingVar = "Moving" } },
        { Function = BBIf, Params = { Src1Var = "Moving", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 75, OffsetAngle = 0, PositionVar = "LandPos" } },
        } },
        { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "LandPos", SrcVar = "LandPos" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenSpinningReturnCatch", BuffAddType = BUFF_STACKS_AND_OVERLAPS, BuffType = BUFF_Internal, Duration = 2.4, MaxStack = 10, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0.1, IsHiddenOnClient = true } },
        { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
        { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
        { Function = BBSpawnMinion, Params = { Name = "DravenAxeLanding", Skin = "TestCubeRender", AiScript = "idle.lua", PosVar = "LandPos", Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true, IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Landing", GoldRedirectTargetVar = "Owner" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Landing", AttackerVar = "Owner", BuffName = "ExpirationTimer", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 2.6, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
        { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Landing", PosVar = "LandPos", EndPosVar = "LandPos", OverrideCastPosVar = "TargetPos", OverrideCastPosition = true, SlotType = ExtraSlots, SlotNumber = 3, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
        { Function = BBSpellBuffRemoveStacks, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenSpinningAttack", NumStacks = 1 } },
      } },
    } },
  } },
}

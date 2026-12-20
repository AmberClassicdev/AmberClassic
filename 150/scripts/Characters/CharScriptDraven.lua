-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Draven: the passive buff (DravenPassive), Wicked Blades on critical strikes (DravenDot) and the Spinning Axe on attack hits
-- (the DravenSpinningAttack buff does that part).
CharOnActivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "APBonusDamageToTowers", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenPassive", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
CharOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Critical, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_AI }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
        { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "OwnerLevel" } },
        { Function = BBMath, Params = { Src1Var = "OwnerLevel", Src1Value = 0, Src2Value = 4, MathOp = MO_MULTIPLY, DestVar = "DotTotal" } },
        { Function = BBMath, Params = { Src1Var = "DotTotal", Src1Value = 0, Src2Value = 30, MathOp = MO_ADD, DestVar = "DotTotal" } },
        { Function = BBMath, Params = { Src1Var = "DotTotal", Src1Value = 0, Src2Value = 4, MathOp = MO_DIVIDE, DestVarTable = "NextBuffVars", DestVar = "TickDamage" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "DravenDot", BuffAddType = BUFF_STACKS_AND_OVERLAPS, BuffType = BUFF_Damage, Duration = 4.05, MaxStack = 20, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "draven_passive_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      } },
    } },
  } },
}
-- Blood Rush (DravenFury) is Instacast in the 150 record (Flags 0x58804), and the client plays no clip of its own for an instant cast: the
-- server plays the record's AnimationName (Spell2) as the cast starts. Reconstruction: the RiotZed 4.17 kit (git.riotzed.com/RiotZed/
-- server-public, MIT) plays it so from the 4.14 traffic (A.castAnimation, blended, not locked); no 2012 source.
CharOnSpellCastBuildingBlocks = {
  { Function = BBGetCastInfo, Params = { DestVar = "SpellName", Info = GetSpellName } },
  { Function = BBIf, Params = { Src1Var = "SpellName", Value2 = "DravenFury", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell2", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = true, Lock = false } },
  } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadSpell, Params = { Name = "cantattack" } },
  { Function = BBPreloadSpell, Params = { Name = "apbonusdamagetotowers" } },
  { Function = BBPreloadSpell, Params = { Name = "championchampiondelta" } },
  { Function = BBPreloadSpell, Params = { Name = "dravenpassive" } },
}

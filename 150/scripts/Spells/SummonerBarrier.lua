-- NOT RETAIL. Barrier (SummonerBarrier), the summoner spell 1.0.0.150 adds for the Proving Grounds' ARAM (AIR 1.70 spell 21, game mode ARAM
-- only). The 1.0.0.150 client ships this script as metadata and preloads only (the seven lines below and the three particles); the rules are
-- written from the 150 client's own data:
--   game_spell_description_SummonerBarrier: "Shields your champion for 125-550 (depending on champion level) for 4 seconds."
--   game_spell_tooltip_SummonerBarrier: "@f2@ second Cooldown", "Temporarily shields @f1@ damage from your champion for 4 seconds."
--   SummonerBarrier.inibin: Cooldown 125, Instacast, AlwaysSelf, CanCastWhileDisabled 1.
--   game_mastery_level1desc_311 (Summoner's Resolve): "Barrier: Reduces cooldown by 20 seconds".
--   LoL wiki, page Barrier (revision of 29 October 2012): "Shields your champion for 100 + (25 x level) for 4 seconds", its table 125 at
--   level 1 to 550 at level 18, cooldown 125 seconds, Summoner's Resolve "Reduces the cooldown by 20 seconds".
-- Reconstruction: the 20 seconds come off
-- before Summoner's Insight's share, the order the 1.0.0.132 summoner scripts use for their flat changes; summoner_barrier_activate.troy is
-- played at the cast and summoner_barrier.troy for as long as the shield holds (the names say so, nothing else does); the shield takes every
-- kind of damage, as the tooltip says "damage". The shield's bookkeeping follows the shipped shields (BlindMonkWOneShield).
NotSingleTargetSpell = true
DoesntBreakShields = true
DoesntTriggerSpellCasts = true
IsDamagingSpell = false
BuffTextureName = "SummonerBarrier.dds"
BuffName = "SummonerBarrier"
OnPreDamagePriority = 3
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "ShieldAmount", RequiredVarTable = "InstanceVars" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "summoner_barrier.troy", BoneName = "BUFFBONE_GLB_GROUND_LOC", Flags = 0, EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, PersistsThroughReconnect = false, BindFlexToOwnerPAR = false, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBIncreaseShield, Params = { UnitVar = "Owner", AmountVar = "ShieldAmount", AmountVarTable = "InstanceVars", Amount = 0, MagicShield = true, PhysicalShield = true } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
  { Function = BBIf, Params = { Src1Var = "ShieldAmount", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBRemoveShield, Params = { UnitVar = "Owner", AmountVar = "ShieldAmount", AmountVarTable = "InstanceVars", Amount = 0, MagicShield = true, PhysicalShield = true } },
  } },
}
BuffOnPreDamageBuildingBlocks = {
  { Function = BBMath, Params = { Src1Var = "DamageAmount", Src1Value = 0, Src2Var = "ShieldAmount", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_MIN, DestVar = "Absorbed" } },
  { Function = BBMath, Params = { Src1Var = "ShieldAmount", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Var = "Absorbed", Src2Value = 0, MathOp = MO_SUBTRACT, DestVarTable = "InstanceVars", DestVar = "ShieldAmount" } },
  { Function = BBMath, Params = { Src1Var = "DamageAmount", Src1Value = 0, Src2Var = "Absorbed", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "DamageAmount" } },
  { Function = BBReduceShield, Params = { UnitVar = "Owner", AmountVar = "Absorbed", Amount = 0, MagicShield = true, PhysicalShield = true } },
  { Function = BBIf, Params = { Src1VarTable = "InstanceVars", Src1Var = "ShieldAmount", Value2 = 0, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
}
SpellUpdateTooltipBuildingBlocks = {
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "Level" } },
  { Function = BBSetVarInTable, Params = { DestVar = "ShieldAmount", SrcValueByLevel = { 125, 150, 175, 200, 225, 250, 275, 300, 325, 350, 375, 400, 425, 450, 475, 500, 525, 550 } } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "ShieldAmount", Index = 1, SlotNumber = 0, SlotNumberVar = "SpellSlot", SlotType = SpellSlots, SlotBook = SPELLBOOK_SUMMONER, TargetVar = "Attacker" } },
  { Function = BBSetVarInTable, Params = { DestVar = "BaseCooldown", SrcValue = 125 } },
  { Function = BBIf, Params = { Src1Var = "defensiveMastery", Src1VarTable = "AvatarVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "BaseCooldown", Src1Value = 0, Src2Value = 20, DestVar = "BaseCooldown", MathOp = MO_SUBTRACT } },
  } },
  { Function = BBIf, Params = { Src1Var = "SummonerCooldownBonus", Src1VarTable = "AvatarVars", Value2 = 0, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBMath, Params = { Src2Var = "SummonerCooldownBonus", Src2VarTable = "AvatarVars", Src1Value = 1, Src2Value = 0, DestVar = "CooldownMultiplier", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "BaseCooldown", Src2Var = "CooldownMultiplier", Src1Value = 0, Src2Value = 0, DestVar = "BaseCooldown", MathOp = MO_MULTIPLY } },
  } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "BaseCooldown", Index = 2, SlotNumber = 0, SlotNumberVar = "SpellSlot", SlotType = SpellSlots, SlotBook = SPELLBOOK_SUMMONER, TargetVar = "Attacker" } },
}
AdjustCooldownBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "BaseCooldown", SrcValue = 125 } },
  { Function = BBIf, Params = { Src1Var = "defensiveMastery", Src1VarTable = "AvatarVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "BaseCooldown", Src1Value = 0, Src2Value = 20, DestVar = "BaseCooldown", MathOp = MO_SUBTRACT } },
  } },
  { Function = BBIf, Params = { Src1Var = "SummonerCooldownBonus", Src1VarTable = "AvatarVars", Value2 = 0, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBMath, Params = { Src2Var = "SummonerCooldownBonus", Src2VarTable = "AvatarVars", Src1Value = 1, Src2Value = 0, DestVar = "CooldownMultiplier", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "BaseCooldown", Src2Var = "CooldownMultiplier", Src1Value = 0, Src2Value = 0, DestVar = "BaseCooldown", MathOp = MO_MULTIPLY } },
  } },
  { Function = BBSetReturnValue, Params = { SrcVar = "BaseCooldown" } },
}
TargetExecuteBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "summoner_cast.troy", Flags = 0, EffectIDVar = "CastParticle", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, PersistsThroughReconnect = false, BindFlexToOwnerPAR = false, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "summoner_barrier_activate.troy", BoneName = "BUFFBONE_GLB_GROUND_LOC", Flags = 0, EffectIDVar = "ActivateParticle", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, PersistsThroughReconnect = false, BindFlexToOwnerPAR = false, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "Level" } },
  { Function = BBSetVarInTable, Params = { DestVar = "ShieldAmount", DestVarTable = "NextBuffVars", SrcValueByLevel = { 125, 150, 175, 200, 225, 250, 275, 300, 325, 350, 375, 400, 425, 450, 475, 500, 525, 550 } } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SummonerBarrier", BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 4, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadParticle, Params = { Name = "summoner_barrier.troy" } },
  { Function = BBPreloadParticle, Params = { Name = "summoner_barrier_activate.troy" } },
  { Function = BBPreloadParticle, Params = { Name = "summoner_cast.troy" } },
}

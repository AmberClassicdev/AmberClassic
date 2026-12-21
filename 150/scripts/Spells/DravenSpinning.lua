-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Spinning Axe: Draven readies an axe (DravenSpinningAttack, one stack per axe, two at most, 5.75 s: the RiotZed 4.17 kit's duration,
-- no 2012 number found). A cast with two in hand renews them.
-- DravenSpinning (CombatEnchancer, 5.75 s) goes with each axe added, as in Riot's traffic (1.0.0.151 replays, Draven unchanged in 151:
-- 679 adds of each, always together); DravenPassive takes it off with the last axe.
-- draven_q_activation.troy is on the hand the new axe goes to, as in that traffic (R_Hand 183, L_Hand 21): the left one when one axe
-- is already in hand (the second axe spins in the left hand, DravenPassive).
SelfExecuteBuildingBlocks = {
  { Function = BBGetBuffCountFromCaster, Params = { DestVar = "Count", TargetVar = "Owner", CasterVar = "Owner", BuffName = "DravenSpinningAttack" } },
  { Function = BBIf, Params = { Src1Var = "Count", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_activation.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "L_Hand", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_activation.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "R_Hand", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenSpinning", IsHiddenOnClient = true, BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 5.75, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenSpinningAttack", BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_CombatEnchancer, Duration = 5.75, MaxStack = 2, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
-- An axe that runs out unused ends with draven_spinning_buff_end_sound.troy on Draven, once whatever the number of axes (1.0.0.151 replays: 63,
-- each in the packet of the DravenSpinning and DravenSpinningAttack removals that no attack or catch goes with).
OnBuffDeactivateBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Expired", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "draven_spinning_buff_end_sound.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
}

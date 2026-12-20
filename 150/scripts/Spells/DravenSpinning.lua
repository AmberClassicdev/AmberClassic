-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Spinning Axe: Draven readies an axe (DravenSpinningAttack, one stack per axe, two at most, 5.75 s: the RiotZed 4.17 kit's duration,
-- no 2012 number found). A cast with two in hand renews them.
-- DravenSpinning (CombatEnchancer, 5.75 s) goes with each axe added, as in Riot's traffic (1.0.0.151 replays, Draven unchanged in 151:
-- 679 adds of each, always together); DravenPassive takes it off with the last axe.
SelfExecuteBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_activation.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenSpinning", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 5.75, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenSpinningAttack", BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_CombatEnchancer, Duration = 5.75, MaxStack = 2, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}

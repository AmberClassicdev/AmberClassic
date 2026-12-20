-- NOT RETAIL. MonkeyKingDecoyClone (1.0.0.132 script: the buff on Wukong's decoy as it appears, MonkeyKing_Copy.troy and the burst timer) with
-- what Riot's server gives the decoy in 1.0.0.150: the 150 spectator replay 97b41d48 (29 October 2012) shows, at each Decoy, MonkeyKingPassive on
-- the decoy with the decoy as caster (aura, 25000 s), and CassiopeiaDeath.troy on the decoy when it dies, the death effect of
-- MonkeyKingDeathParticle (1.0.0.132 script: BuffOnDeath). Both are what CharScriptMonkeyKing gives a Wukong as he appears; Riot's decoy runs it,
-- ours (a pet clone) does not, so the buff that marks the decoy gives them. Seen the same way in the 1.0.0.151 replays (28 casts).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "MonkeyKingPassive", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "MonkeyKingDeathParticle", BuffAddType = BUFF_RENEW_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}

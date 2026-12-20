-- HallucinateApplicator (1.0.0.132 script: it makes Shaco's clone and gives it its buffs). The 132 order is HallucinateFull, then Backstab, and
-- the hit hooks run in that order: HallucinateFull deals 75 % of the swing as Shaco's hit and zeroes the swing, so Backstab's x1.2 multiplied
-- nothing. In Riot's 151 and 152 replays (10 games with Shaco) a clone hit that carries Backstab's AbsoluteZero_tar.troy is 1.2 times a clone
-- hit that does not (64.3 and 77.6 on the same Blitzcrank, 66.4 and 80.1 on the same Diana): Backstab multiplies the swing before
-- HallucinateFull deals it. The 150 script is not in the client; the clone gets Backstab first here, which gives that result.
Patches = {
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "Backstab" }, Blocks = {} },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "HallucinateFull" }, Before = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Other1", AttackerVar = "Owner", BuffName = "Backstab", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}

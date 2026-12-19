-- NOT RETAIL. CharScriptJax (1.0.0.132 character script) with the 1.0.0.138 change to Relentless Assault, Jax's passive: "Jax gains stacks
-- even if his attacks miss or are dodged" (Jax's patch history on the League of Legends wiki). JaxPassive adds the attack speed stack
-- (JaxRelentlessAssaultAS) in BuffOnHitUnit, which a missed or dodged attack never reaches here; the character's CharOnMiss (made by this
-- patch) adds the same stack, with the 132 block's parameters (2.5 s, the wiki's "Relentless Assault lasts for 2.5 seconds"). The third-hit
-- count of Grandmaster's Might still counts landed attacks only.
Patches = {
  { Global = "CharOnMissBuildingBlocks", Append = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JaxRelentlessAssaultAS",
          BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_CombatEnchancer, MaxStack = 0, MaxStackVar = "UltStacks", MaxStackVarTable = "CharVars",
          NumberOfStacks = 1, Duration = 2.5, TickRate = 0, StacksExclusive = true, CanMitigateDuration = false, IsHiddenOnClient = false,
          BuffVarsTable = "NextBuffVars" } },
    } },
}

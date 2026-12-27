-- NOT RETAIL. CharScriptJax (1.0.0.132 character script) with the 1.0.0.138 change to Relentless Assault, Jax's passive: "Jax gains stacks
-- even if his attacks miss or are dodged" (Jax's patch history on the League of Legends wiki). JaxPassive adds the attack speed stack
-- (JaxRelentlessAssaultAS) in BuffOnHitUnit, which a missed or dodged attack never reaches here; the character's CharOnMiss (made by this
-- patch) adds the same stack, with the 132 block's parameters (2.5 s, the wiki's "Relentless Assault lasts for 2.5 seconds"). The third-hit
-- count of Grandmaster's Might still counts landed attacks only.
-- The spell tooltips computed here had stayed at 132: Counter Strike's (+@f2@) is 0.5 bonus attack damage (V1.0.0.133: "50/75/100/125/150 (+0.5
-- bonus attack damage)"), Grandmaster's Might's armor @f2@ is 25/35/45 + 0.3 bonus attack damage and its magic resist @f1@ 25/35/45 + 0.2
-- ability power (V1.0.0.136). Riot's 1.0.0.150 and 151 replays (0x7D) send these figures; the spells themselves already dealt and gave them.
Patches = {
  { Global = "CharOnMissBuildingBlocks", Append = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JaxRelentlessAssaultAS",
          BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_CombatEnchancer, MaxStack = 0, MaxStackVar = "UltStacks", MaxStackVarTable = "CharVars",
          NumberOfStacks = 1, Duration = 2.5, TickRate = 0, StacksExclusive = true, CanMitigateDuration = false, IsHiddenOnClient = false,
          BuffVarsTable = "NextBuffVars" } },
    } },
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Function = "BBMath", Where = { DestVar = "BonusAD2" }, Set = { Src2Value = 0.5 } },
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "BonusADAP" }, Set = { SrcValueByLevel = { 25, 35, 45 } } },
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Function = "BBMath", Where = { DestVar = "BonusAD", Src2Var = "Multiplier" }, Remove = { "Src2Var" }, Set = { Src2Value = 0.3 } },
}

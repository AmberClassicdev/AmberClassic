-- NOT RETAIL. LightningRodApplicator (1.0.0.132 script, Ionic Spark 3178). 1.0.0.150 shows the charge: its files hold two buffs with an icon that 132
-- lacks, LightningRodCounter (3178_IonicSparkCharge) and LightningRodReady (3178_IonicSpark). Riot's 1.0.0.150 replay with the item: each hit adds
-- one LightningRodCounter (type 2, 25000 s: counts 1, 2, 3), the third also adds LightningRodReady and the counter goes on the next tick; the fourth
-- hit fires the chain (AttackCounter 3, unchanged) and LightningRodReady goes. Here both go in the hit itself.
Patches = {
  { Global = "BuffOnHitUnitBuildingBlocks", Function = "BBMath", Where = { DestVar = "AttackCounter" }, Blocks = {
    { Function = "Matched" },
    { Function = BBIf, Params = { Src1Var = "AttackCounter", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffClear, Params = { TargetVar = "Owner", BuffName = "LightningRodCounter" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "LightningRodReady", BuffAddType = BUFF_REPLACE_EXISTING,
        BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
        StacksExclusive = true, CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "LightningRodCounter", BuffAddType = BUFF_STACKS_AND_RENEWS,
        BuffType = BUFF_CombatEnchancer, MaxStack = 3, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
        StacksExclusive = true, CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
  } },
  { Global = "BuffOnHitUnitBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "AttackCounter", SrcValue = 0 }, Blocks = {
    { Function = "Matched" },
    { Function = BBSpellBuffClear, Params = { TargetVar = "Owner", BuffName = "LightningRodReady" } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSpellBuffClear, Params = { TargetVar = "Owner", BuffName = "LightningRodCounter" } },
    { Function = BBSpellBuffClear, Params = { TargetVar = "Owner", BuffName = "LightningRodReady" } },
  } },
}

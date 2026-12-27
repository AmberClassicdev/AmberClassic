-- NOT RETAIL. The Bloodthirster (1.0.0.132 script: +1 attack damage and +0.25% life steal per kill, 40 stacks at most, all lost on death) at
-- its 1.0.0.150 figures. Patch notes V1.0.0.136, Items, The Bloodthirster: "Life steal per stack reduced to 0.2% from 0.25%. Now only
-- loses half stacks on death rather than all of them." The 1.0.0.150 client text says the same (game_item_tooltip_3072: "Each stack grants
-- +1 Attack Damage and +0.2% Life Steal (max: +40 Attack Damage and +8% Life Steal). Half of the current stacks are lost upon death.").
-- An odd number of stacks keeps the smaller half: in Riot's 1.0.0.150/151 replays 5 stacks lose 3, 7 lose 4, 13 lose 7, 19 lose 10, 21 lose 11
-- and 1 loses 1 (the attack damage lost at the death against the kills counted since the purchase), with 0.2% life steal for each stack lost.
Patches = {
  { Global = "ItemOnKillBuildingBlocks", Function = "BBMath", Where = { DestVar = "PercentLifeSteal", MathOp = "MO_ADD" }, Set = { Src2Value = 0.002 } },
  { Global = "ItemOnKillBuildingBlocks", Function = "BBMath", Where = { DestVar = "PercentLifeSteal", MathOp = "MO_MIN" }, Set = { Src2Value = 0.08 } },
  { Global = "ItemOnDeathBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "PhysicalDamageBonus" }, Blocks = {
      { Function = BBMath, Params = { Src1Var = "PhysicalDamageBonus", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0.5, DestVar = "PhysicalDamageBonus", DestVarTable = "InstanceVars", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "PhysicalDamageBonus", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0, DestVar = "PhysicalDamageBonus", DestVarTable = "InstanceVars", MathOp = MO_ROUNDDOWN } },
    } },
  { Global = "ItemOnDeathBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "PercentLifeSteal" }, Blocks = {
      { Function = BBMath, Params = { Src1Var = "PhysicalDamageBonus", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0.002, DestVar = "PercentLifeSteal", DestVarTable = "InstanceVars", MathOp = MO_MULTIPLY } },
    } },
}

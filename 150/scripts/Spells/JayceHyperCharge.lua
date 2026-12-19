-- NOT RETAIL. Hyper Charge, 1.0.0.150 (Jayce released in 1.0.0.140). The globals are the 150 file's. Jayce's next Effect1 attacks have the
-- highest attack speed and deal Effect4 percent of their damage (150 tooltip). From the RiotZed public source (4.16/4.17 traffic): +300% attack
-- speed (the cap makes them maximum-speed attacks), at most 3.6 s, the cast resets the attack timer, and the shots are
-- JayceHyperChargeRangedAttack (extra slot 4) through an attack override, which the server sends as casts so the client draws that spell.
-- When the buff ends the override goes back to the transform's charged shot if it still waits (JaycePassiveRangedAttack), else is removed.
SelfExecuteBuildingBlocks = {
  {Function = BBGetSpellEffect, Params = {DestVar = "Left", DestVarTable = "NextBuffVars", Effect = 1}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Percent", Effect = 4}},
  {Function = BBMath, Params = {Src1Var = "Percent", Src1Value = 0, Src2Value = 100, DestVar = "Scale", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JayceHyperCharge", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3.6, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBCancelAutoAttack, Params = {TargetVar = "Owner", Reset = true}},
}
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "Left", RequiredVarTable = "InstanceVars"}},
  {Function = BBRequireVar, Params = {RequiredVar = "Scale", RequiredVarTable = "InstanceVars"}},
  {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "JayceStanceGun"}, SubBlocks = {
    {Function = BBOverrideAutoAttack, Params = {SpellSlot = 4, SlotType = ExtraSlots, OwnerVar = "Owner", AutoAttackSpellLevel = 1, CancelAttack = false}},
  }},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "JaycePassiveRangedAttack"}, SubBlocks = {
    {Function = BBOverrideAutoAttack, Params = {SpellSlot = 3, SlotType = ExtraSlots, OwnerVar = "Owner", AutoAttackSpellLevel = 1, CancelAttack = false}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBRemoveOverrideAutoAttack, Params = {OwnerVar = "Owner", CancelAttack = false}},
  }},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", Delta = 3}},
}
BuffOnHitUnitBuildingBlocks = {
  {Function = BBMath, Params = {Src1Var = "DamageAmount", Src2Var = "Scale", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0,
    DestVar = "DamageAmount", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "Left", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, DestVar = "Left",
    DestVarTable = "InstanceVars", MathOp = MO_SUBTRACT}},
  {Function = BBIf, Params = {Src1Var = "Left", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_LESS_THAN_OR_EQUAL}, SubBlocks = {
    {Function = BBSpellBuffRemoveCurrent, Params = {TargetVar = "Owner"}},
  }},
}

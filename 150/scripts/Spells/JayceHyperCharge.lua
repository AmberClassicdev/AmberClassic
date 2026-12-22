-- NOT RETAIL. Hyper Charge, 1.0.0.150 (Jayce released in 1.0.0.140). The globals are the 150 file's. Jayce's next Effect1 attacks have the
-- highest attack speed and deal Effect4 percent of their damage (150 tooltip). From the RiotZed public source (4.16/4.17 traffic): +300% attack
-- speed (the cap makes them maximum-speed attacks), at most 3.6 s, the cast resets the attack timer, and the shots are
-- JayceHyperChargeRangedAttack (extra slot 4) through an attack override, which the server sends as casts so the client draws that spell.
-- The hidden JayceHyperChargeVFX rides with it (same type and 3.6 s, gone when the shots are spent), as RiotZed records from 4.14-4.16
-- traffic: its 150 file draws the second set of exhaust and weapon-gap effects (AutoBuffActivateEffect 1-4) that JayceHyperCharge's file does not.
-- When the buff ends the override goes back to the transform's charged shot if it still waits (JaycePassiveRangedAttack), else is removed.
-- The cast replaces ranged_attack1 and ranged_attack2 by the charged clips ranged_spell2_attack1 and 2, and nothing gives them back: in Riot's replays
-- (1.0.0.146 to 152) they stay for the rest of the game, in both forms, from the first Hyper Charge on. Kept as Riot's players saw it.
SelfExecuteBuildingBlocks = {
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "ranged_attack1", OverrideAnim = "ranged_spell2_attack1", OwnerVar = "Owner" } },
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "ranged_attack2", OverrideAnim = "ranged_spell2_attack2", OwnerVar = "Owner" } },
  {Function = BBGetSpellEffect, Params = {DestVar = "Left", DestVarTable = "NextBuffVars", Effect = 1}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Percent", Effect = 4}},
  {Function = BBMath, Params = {Src1Var = "Percent", Src1Value = 0, Src2Value = 100, DestVar = "Scale", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE}},
  {Function = BBSetVarInTable, Params = {DestVar = "HyperScale", DestVarTable = "CharVars", SrcVar = "Scale", SrcVarTable = "NextBuffVars"}},
  {Function = BBSetVarInTable, Params = {DestVar = "HyperFlying", DestVarTable = "CharVars", SrcValue = 0}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JayceHyperCharge", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3.6, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JayceHyperChargeVFX", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3.6, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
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
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JayceHyperChargeVFX"}},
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
-- The shots are counted as they leave: in Riot's 150/151 replays the buff ends 0.10 s after the third attack starts (30 of 30), whatever the
-- distance. The percentage is applied where they land, by CharScriptJayce, on the shots in flight.
BuffOnLaunchAttackBuildingBlocks = {
  {Function = BBMath, Params = {Src1Var = "HyperFlying", Src1VarTable = "CharVars", Src1Value = 0, Src2Value = 1, DestVar = "HyperFlying",
    DestVarTable = "CharVars", MathOp = MO_ADD}},
  {Function = BBGetGameTime, Params = {SecondsVar = "HyperShotAt", SecondsVarTable = "CharVars"}},
  {Function = BBMath, Params = {Src1Var = "Left", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, DestVar = "Left",
    DestVarTable = "InstanceVars", MathOp = MO_SUBTRACT}},
  {Function = BBIf, Params = {Src1Var = "Left", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_LESS_THAN_OR_EQUAL}, SubBlocks = {
    {Function = BBSpellBuffRemoveCurrent, Params = {TargetVar = "Owner"}},
  }},
}

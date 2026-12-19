-- NOT RETAIL. ViktorAugmentQ (1.0.0.132 script: the Augment: Power buff) with the 1.0.0.136 changes to Power Transfer (Viktor's patch history on the
-- League of Legends wiki, V1.0.0.136): "Augment Power now grants movement speed when the missile is launched rather than when the cast animation
-- begins" and "Fixed a bug where Augment Power's movement speed lasted only 2 seconds instead of the intended 3." The Haste of BuffOnSpellCast
-- goes; BuffOnLaunchMissile gives it when the ViktorPowerTransfer missile leaves Viktor, for 3 seconds (the 30% of the script is kept, as the
-- wiki's October 2012 page states).
Patches = {
  { Global = "BuffOnSpellCastBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "Haste" }, Blocks = {} },
  { Global = "BuffOnLaunchMissileBuildingBlocks", Append = {
    { Function = BBGetCastInfo, Params = { DestVar = "SpellName", Info = GetSpellName } },
    { Function = BBIf, Params = { Src1Var = "SpellName", Value2 = "ViktorPowerTransfer", CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "MoveSpeedMod", DestVarTable = "NextBuffVars", SrcValue = 0.3 } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "Haste", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
  } },
}

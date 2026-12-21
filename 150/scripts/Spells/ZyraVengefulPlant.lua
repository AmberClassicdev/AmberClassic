-- Zyra, Rise of the Thorns: the Vengeful Plant, the plant her form shows (ZyraPQueenOfThorns spawns it and plays its clips; see there for
-- the source). NOT RETAIL: written for Amberline. On a ZyraThornPlant that cannot act or be targeted; Attacker is Zyra. Shown 1.25 times its
-- size (Riot 152: 1.25). Once the form is over (its Death clip played), the clip is paused 1.56 s later and the plant goes when she respawns
-- (Riot 152: paused 1.566 and 1.562 s after the Death clip, killed in the frame of her respawn).
-- The 1.0.0.150 stub's AutoBuffActivateEffect, Temp_Zyra_Plant_Enrage.troy, is not in the 1.0.0.150 client and is not sent.
OnBuffActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Withered", SrcValue = 0 } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncScaleSkinCoef, Params = { OwnerVar = "Owner", Scale = 0.25 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBIf, Params = { Src1Var = "Withered", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Attacker", CasterVar = "Attacker", BuffName = "ZyraPQueenOfThorns" }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Withered", SrcValue = 1 } },
      { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Value = 1.56, MathOp = MO_ADD, DestVarTable = "InstanceVars", DestVar = "PauseAt" } },
    } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Withered", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Now", Src2Var = "PauseAt", Src2VarTable = "InstanceVars", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBPauseAnimation, Params = { UnitVar = "Owner", Pause = true } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Withered", SrcValue = 2 } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Withered", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Attacker", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.01,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}

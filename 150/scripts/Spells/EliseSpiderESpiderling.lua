-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- A spiderling in the air with Elise (see EliseSpiderEInitial for the sources): it plays the same clips, is untargetable and unable to
-- move or attack, vanishes with her at the top, and comes down 200 from her (the distance the 4.14 traffic shows; where on that ring is
-- a judgement). It is back in reach when she is. Riot's 1.0.0.150 traffic (replays 14aa14e8, 97b41d48, see 150/replays): Ult_C (0.5,
-- locked, unblended) as she rises, Ult_D looped, locked and unblended with Elise's first quarter-second tick, Ult_E as she comes down.
OnBuffActivateBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Start", SrcVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Legs", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Hidden", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Landed", SrcValue = 0 } },
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
  { Function = BBPlayAnimation, Params = { AnimationName = "Ult_C", ScaleTime = 0.5, TargetVar = "Owner", Loop = false, Blend = false, Lock = true } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
  { Function = BBIfHasBuff, Params = { OwnerVar = "Elise", BuffName = "EliseSpiderE" }, SubBlocks = {
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Start", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Elapsed" } },
    { Function = BBIf, Params = { Src1Var = "Legs", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Elapsed", Value2 = 0.25, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Legs", SrcValue = 1 } },
        { Function = BBPlayAnimation, Params = { AnimationName = "Ult_D", ScaleTime = 0, TargetVar = "Owner", Loop = true, Blend = false, Lock = true } },
      } },
    } },
    { Function = BBIf, Params = { Src1Var = "Hidden", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "RappelSet", Src1VarTable = "CharVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Elapsed", Value2 = 0.5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
          { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Hidden", SrcValue = 1 } },
          { Function = BBSetStatus, Params = { Status = SetNoRender, TargetVar = "Owner", SrcValue = true } },
        } },
      } },
    } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Landed", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Landed", SrcValue = 1 } },
    { Function = BBSetStatus, Params = { Status = SetNoRender, TargetVar = "Owner", SrcValue = false } },
    { Function = BBIf, Params = { Src1Var = "Elise", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBGetRandomPointInAreaUnit, Params = { TargetVar = "Elise", Radius = 200, InnerRadius = 200, ResultVar = "PetPos" } },
      { Function = BBTeleportToPosition, Params = { OwnerVar = "Owner", CastPositionName = "PetPos" } },
      { Function = BBPlayAnimation, Params = { AnimationName = "Ult_E", ScaleTime = 0.5, TargetVar = "Owner", Loop = false, Blend = false, Lock = true } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Elise", BuffName = "EliseUnlockAnimation", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 0.5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
    } },
  } },
    { Function = BBIfHasBuff, Params = { OwnerVar = "Elise", BuffName = "EliseSpiderEDescentTrigger" }, SubBlocks = {
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
  { Function = BBIf, Params = { Src1Var = "Landed", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Landed", SrcValue = 1 } },
    { Function = BBSetStatus, Params = { Status = SetNoRender, TargetVar = "Owner", SrcValue = false } },
    { Function = BBIf, Params = { Src1Var = "Elise", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBGetRandomPointInAreaUnit, Params = { TargetVar = "Elise", Radius = 200, InnerRadius = 200, ResultVar = "PetPos" } },
      { Function = BBTeleportToPosition, Params = { OwnerVar = "Owner", CastPositionName = "PetPos" } },
      { Function = BBPlayAnimation, Params = { AnimationName = "Ult_E", ScaleTime = 0.5, TargetVar = "Owner", Loop = false, Blend = false, Lock = true } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Elise", BuffName = "EliseUnlockAnimation", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 0.5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
    } },
  } },
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = true } },
}

-- Syndra, Unleashed Power (R), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Syndra gathers three spheres plus every Dark Sphere within CastRadius of her (seven at most; the Dark Spheres are spent) and fires them at
-- an enemy champion: each deals Effect1 + Coefficient * AP magic damage. Reconstruction: the shots land together when a sphere fired at
-- MissileSpeed would reach the target from Syndra (SyndraRSpell on the target counts them); rank 3's longer reach is not applied.
TargetExecuteBuildingBlocks = {
  { Function = BBGetSpellEffect, Params = { DestVar = "Gather", DataField = "CastRadius" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Count", DestVarTable = "NextBuffVars", SrcValue = 3 } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Gather",
      Flags = "AffectFriends AffectMinions AffectUntargetable ", IteratorVar = "Sphere", BuffNameFilter = "SyndraQSpell",
      InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Count", Src1VarTable = "NextBuffVars", Value2 = 7, CompareOp = CO_LESS_THAN }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "Count", Src1VarTable = "NextBuffVars", Src1Value = 0, Src2Value = 1, DestVar = "Count",
          DestVarTable = "NextBuffVars", MathOp = MO_ADD } },
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Sphere", AttackerVar = "Owner", BuffName = "SyndraQSpell" } },
    } },
  } },
  { Function = BBDistanceBetweenObjects, Params = { DestVar = "Reach", ObjectVar1 = "Owner", ObjectVar2 = "Target" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Speed", DataField = "MissileSpeed" } },
  { Function = BBMath, Params = { Src1Var = "Reach", Src2Var = "Speed", Src1Value = 0, Src2Value = 0, DestVar = "Flight", MathOp = MO_DIVIDE } },
  { Function = BBMath, Params = { Src1Var = "Flight", Src1Value = 0, Src2Value = 0.05, DestVar = "Flight", MathOp = MO_ADD } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "SyndraRSpell",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
      DurationVar = "Flight", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
}

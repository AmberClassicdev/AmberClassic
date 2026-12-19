-- Varus, Chain of Corruption: the spread from the rooted champion (see VarusR.lua). NOT RETAIL: written for Amberline.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Varus", SrcVar = "Attacker" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Reach", SpellName = "VarusRSecondary", DataField = "CastRadius" } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Varus", CenterVar = "Owner", Range = 0, RangeVar = "Reach",
      Flags = "AffectEnemies AffectHeroes ", IteratorVar = "Unit", BuffNameFilter = "VarusRHit", InclusiveBuffFilter = false }, SubBlocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Unit", CasterVar = "Varus", BuffName = "VarusRTether" }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Source", DestVarTable = "NextBuffVars", SrcVar = "Owner" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Varus", BuffName = "VarusRTether", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.5, BuffVarsTable = "NextBuffVars", TickRate = 0,
          CanMitigateDuration = false, IsHiddenOnClient = true } },
    } },
  } },
}

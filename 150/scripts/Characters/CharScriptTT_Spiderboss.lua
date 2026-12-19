-- NOT RETAIL. Vilemaw (1.0.0.150, the new Twisted Treeline, TT_Spiderboss): the 1.0.0.150 character script ships without code.
-- Sources: LoL wiki, page Vilemaw (revision of 8 November 2012): health "5011 + 280 per player level and 150 per minute", damage
-- "143 + 8 per minute", armor 35, magic resist 30 (the two the 1.0.0.150 record holds), first spawn 10:00 and respawn 5:00 (the map's
-- NeutralMinionSpawn: GroupDelaySpawnTime 515, GroupsRespawnTime 300); 1.0.0.151 then "reduced Vilemaw starting damage, increased his
-- starting health, and reduced his health scaling" (patch notes V1.0.0.151), so these are the 1.0.0.150 figures.
-- The growth is written with the two 1.0.0.132 buffs the Rift's monsters use for the same rule: HPByPlayerLevel (HPPerLevel x the
-- highest champion level, as CharScriptDragon adds it) and GlobalMonsterBuff (healthPerMinute and damagePerMinute from spawnTime, as
-- CharScriptAncientGolem adds it). Reconstruction: the record's own base (2800 health, 130 damage) stays the base, and the minutes count
-- from Vilemaw's first spawn (600 s, as the Ancient Golem's spawnTime 101 is its own); the wiki's 5011 and 143 are its readings of a
-- live Vilemaw, not reproduced exactly.
CharOnActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "spawnTime", DestVarTable = "NextBuffVars", SrcValue = 600 } },
  { Function = BBSetVarInTable, Params = { DestVar = "healthPerMinute", DestVarTable = "NextBuffVars", SrcValue = 150 } },
  { Function = BBSetVarInTable, Params = { DestVar = "damagePerMinute", DestVarTable = "NextBuffVars", SrcValue = 8 } },
  { Function = BBSetVarInTable, Params = { DestVar = "goldPerMinute", DestVarTable = "NextBuffVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "expPerMinute", DestVarTable = "NextBuffVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "upgradeTimer", DestVarTable = "NextBuffVars", SrcValue = true } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "GlobalMonsterBuff", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
    CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TT_SpiderbossApplicator", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
    CanMitigateDuration = false, IsHiddenOnClient = true } },
}
UpdateSelfBuffStatsBuildingBlocks = {
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "HPByPlayerLevel" } },
  { Function = BBElse, Params = { }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "HPPerLevel", DestVarTable = "NextBuffVars", SrcValue = 280 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "HPByPlayerLevel", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
-- Corrosion (TT_SpiderbossAttackDebuff): one stack for a melee hit, four for a long ranged one, sixty at most (wiki, above).
-- Reconstruction: a hit on a target within 500 units counts as melee (Vilemaw's record gives one attack range, 1200, for both); each hit
-- renews the stacks for 10 seconds (no source gives the duration). The slam's fifteen stacks belong to its own spell, not written.
CharOnHitUnitBuildingBlocks = {
  { Function = BBDistanceBetweenObjects, Params = { DestVar = "Distance", ObjectVar1 = "Owner", ObjectVar2 = "Target" } },
  { Function = BBIf, Params = { Src1Var = "Distance", Value2 = 500, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "TT_SpiderbossAttackDebuff", BuffAddType = BUFF_STACKS_AND_RENEWS,
      StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 60, NumberOfStacks = 1, Duration = 10, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
  { Function = BBElse, Params = { }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "TT_SpiderbossAttackDebuff", BuffAddType = BUFF_STACKS_AND_RENEWS,
      StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 60, NumberOfStacks = 4, Duration = 10, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}

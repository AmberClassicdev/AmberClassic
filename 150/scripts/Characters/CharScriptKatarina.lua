-- NOT RETAIL. Katarina, 1.0.0.150 (the kit remade in 1.0.0.145). The 150 client's CharScriptKatarina keeps only its preloads
-- (KatarinaPassive, ChampionChampionDelta, APBonusDamageToTowers), so the character script is written here from the 1.0.0.132 one:
-- the passive is now KatarinaPassive (150 preload) instead of Voracity, and Killer Instincts (gone in 145) is no longer tracked.
-- A basic attack on a unit carrying Bouncing Blade's mark detonates it (KatarinaQMarkSpellShieldCheck, see that script).
CharOnActivateBuildingBlocks = {
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KatarinaPassive", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "APBonusDamageToTowers", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
}
CharOnHitUnitBuildingBlocks = {
  {Function = BBIfHasBuff, Params = {OwnerVar = "Target", AttackerVar = "Owner", BuffName = "KatarinaQMark"}, SubBlocks = {
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "KatarinaQMarkSpellShieldCheck",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.25,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
  }},
}
CharOnDisconnectBuildingBlocks = {
  {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Owner", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
    SlotNumber = 6, SlotType = InventorySlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
    UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false}},
}
PreLoadBuildingBlocks = {
  {Function = BBPreloadSpell, Params = {Name = "katarinapassive"}},
  {Function = BBPreloadSpell, Params = {Name = "championchampiondelta"}},
  {Function = BBPreloadSpell, Params = {Name = "apbonusdamagetotowers"}},
  {Function = BBPreloadSpell, Params = {Name = "katarinaqmarkspellshieldcheck"}},
}

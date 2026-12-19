-- NOT RETAIL. Kha'Zix, 1.0.0.150 (released in 1.0.0.148). The 150 client keeps his character script (with preloads only) in
-- Characters/Khazix/ rather than Characters/Khazix/Scripts/. He carries KhazixPassive (Unseen Threat) and the two internal buffs every
-- 1.0.0.132 champion script adds. Each rank of Void Assault gives one evolution point (150 tooltip: "Ranking up Void Assault allows Kha'Zix
-- to evolve one of his abilities"; KhazixR Effect5 lists 1, 2, 3 evolutions available). The client spends a point with its evolve request
-- (SpellSystem.Evolve); KhazixPassive.lua swaps in the evolved spells. The extra point for winning The Hunt is On! against Rengar is KhazixHunt.lua's.
-- Unseen Threat's bonus magic damage by level (KhazixPassive.lua): LoL Wikia, Kha'Zix, rev 1461317 (2012-11-12), the table since rev 1020511
-- (2012-09-21); the V1.0.0.154 notes give the same ends ("15-220").
SetVarsByLevelBuildingBlocks = {
  {Function = BBSetVarInTable, Params = {DestVarTable = "CharVars", DestVar = "UnseenThreatDamage",
    SrcValueByLevel = {15, 20, 25, 35, 45, 55, 65, 75, 85, 95, 110, 125, 140, 155, 170, 185, 200, 220}}},
}
CharOnActivateBuildingBlocks = {
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixPassive", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "APBonusDamageToTowers", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
}
CharOnLevelUpSpellBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "Slot", Value2 = 3, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBAddEvolvePoints, Params = {TargetVar = "Owner", Delta = 1}},
  }},
}
CharOnDisconnectBuildingBlocks = {
  {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Owner", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
    SlotNumber = 6, SlotType = InventorySlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
    UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false}},
}

-- NOT RETAIL. Kha'Zix, 1.0.0.150 (released in 1.0.0.148). The 150 client keeps his character script (with preloads only) in
-- Characters/Khazix/ rather than Characters/Khazix/Scripts/. He carries KhazixPassive (Unseen Threat) and the two internal buffs every
-- 1.0.0.132 champion script adds. Evolutions (KhazixQEvo ... KhazixREvo, KhazixQLong ...) are not written yet: the server does not take the
-- client's evolve request.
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
CharOnDisconnectBuildingBlocks = {
  {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Owner", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
    SlotNumber = 6, SlotType = InventorySlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
    UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false}},
}

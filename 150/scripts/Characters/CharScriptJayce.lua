-- NOT RETAIL. Jayce, 1.0.0.150 (released in 1.0.0.140). The 150 client ships his character script with preloads only. He starts in hammer
-- stance (JayceStanceHammer) with Transform at rank 1 (BBIncSpellLevel, as the 1.0.0.132 Karma script gives Mantra its first rank). His
-- attacks play the attack slots of his character data, set by the non-retail BBSetAttackSlots150: the hammer's base attacks (0, 1) and
-- CritAttack (4); the cannon's ExtraAttack2/3 (JayceRangedAttack, JayceRangedAttack2) and ExtraCritAttack1 (JayceRangedCritAttack), at
-- JayceRangedAttack's missile speed (the stance scripts). An auto-attack override is not used: the 150 client ignores SetAutocastSpellSlot
-- -1 (the protocol thread, from the 150 exe), so the hammer could not take it back. The charged shots (JaycePassiveRangedAttack,
-- JayceHyperChargeRangedAttack) therefore play as plain cannon shots; their effects are the buffs' (JaycePassiveRangedAttack.lua,
-- JayceHyperCharge.lua). Lightning Field's passive gives mana on each hammer hit (JayceStanceHammer).
CharOnActivateBuildingBlocks = {
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JayceStanceHammer", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "APBonusDamageToTowers", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBIncSpellLevel, Params = {SpellSlotOwnerVar = "Owner", SpellSlot = 3, SlotType = SpellSlots}},
  {Function = BBSetAttackSlots150, Params = {TargetVar = "Owner", Slot1 = 0, Slot2 = 1, CritSlot = 4}},
  {Function = BBSetVarInTable, Params = {DestVar = "HammerReady0", DestVarTable = "CharVars", SrcValue = 0}},
  {Function = BBSetVarInTable, Params = {DestVar = "HammerReady1", DestVarTable = "CharVars", SrcValue = 0}},
  {Function = BBSetVarInTable, Params = {DestVar = "HammerReady2", DestVarTable = "CharVars", SrcValue = 0}},
  {Function = BBSetVarInTable, Params = {DestVar = "GunReady0", DestVarTable = "CharVars", SrcValue = 0}},
  {Function = BBSetVarInTable, Params = {DestVar = "GunReady1", DestVarTable = "CharVars", SrcValue = 0}},
  {Function = BBSetVarInTable, Params = {DestVar = "GunReady2", DestVarTable = "CharVars", SrcValue = 0}},
}
CharOnDisconnectBuildingBlocks = {
  {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Owner", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
    SlotNumber = 6, SlotType = InventorySlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
    UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false}},
}

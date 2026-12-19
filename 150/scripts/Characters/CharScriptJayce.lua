-- NOT RETAIL. Jayce, 1.0.0.150 (released in 1.0.0.140). The 150 client ships his character script with preloads only. He starts in hammer
-- stance (JayceStanceHammer) with Transform at rank 1 (BBIncSpellLevel, as the 1.0.0.132 Karma script gives Mantra its first rank). His
-- cannon attacks are attack spells in empty extra slots, as the RiotZed public source does from 4.17 traffic: extra slot 5 is set to
-- JayceRangedAttack and, before each attack in cannon stance, the attack is overridden with JayceHyperChargeRangedAttack (extra slot 4)
-- while Hyper Charge lasts, JaycePassiveRangedAttack (extra slot 3) while the transform's charge waits, else extra slot 5. In hammer
-- stance the override is removed. Lightning Field's passive gives mana on each hammer hit (JayceStanceHammer).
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
  {Function = BBSetSpell, Params = {SlotNumber = 5, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "JayceRangedAttack", TargetVar = "Owner"}},
  {Function = BBSetVarInTable, Params = {DestVar = "HammerReady0", DestVarTable = "CharVars", SrcValue = 0}},
  {Function = BBSetVarInTable, Params = {DestVar = "HammerReady1", DestVarTable = "CharVars", SrcValue = 0}},
  {Function = BBSetVarInTable, Params = {DestVar = "HammerReady2", DestVarTable = "CharVars", SrcValue = 0}},
  {Function = BBSetVarInTable, Params = {DestVar = "GunReady0", DestVarTable = "CharVars", SrcValue = 0}},
  {Function = BBSetVarInTable, Params = {DestVar = "GunReady1", DestVarTable = "CharVars", SrcValue = 0}},
  {Function = BBSetVarInTable, Params = {DestVar = "GunReady2", DestVarTable = "CharVars", SrcValue = 0}},
}
CharOnPreAttackBuildingBlocks = {
  {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "JayceStanceGun"}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "AttackSlot", SrcValue = 5}},
    {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "JaycePassiveRangedAttack"}, SubBlocks = {
      {Function = BBSetVarInTable, Params = {DestVar = "AttackSlot", SrcValue = 3}},
    }},
    {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "JayceHyperCharge"}, SubBlocks = {
      {Function = BBSetVarInTable, Params = {DestVar = "AttackSlot", SrcValue = 4}},
    }},
    {Function = BBOverrideAutoAttack, Params = {SpellSlot = 0, SpellSlotVar = "AttackSlot", SlotType = ExtraSlots, OwnerVar = "Owner",
      AutoAttackSpellLevel = 1, CancelAttack = false}},
  }},
}
CharOnDisconnectBuildingBlocks = {
  {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Owner", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
    SlotNumber = 6, SlotType = InventorySlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
    UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false}},
}

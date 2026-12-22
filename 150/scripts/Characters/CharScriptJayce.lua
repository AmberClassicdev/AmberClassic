-- NOT RETAIL. Jayce, 1.0.0.150 (released in 1.0.0.140). The 150 client ships his character script with preloads only. He starts in hammer
-- stance (JayceStanceHammer) with Transform at rank 1 (BBIncSpellLevel, as the 1.0.0.132 Karma script gives Mantra its first rank). His
-- attacks play the attack slots of his character data, set by the non-retail BBSetAttackSlots150: the hammer's base attacks (0, 1) and
-- CritAttack (4); the cannon's ExtraAttack2/3 (JayceRangedAttack, JayceRangedAttack2) and ExtraCritAttack1 (JayceRangedCritAttack), at
-- JayceRangedAttack's missile speed (the stance scripts). The charged shots (the transform's, JaycePassiveRangedAttack, and Hyper Charge's,
-- JayceHyperChargeRangedAttack) are auto-attack overrides set and removed by their buffs, which the server sends as casts of those spells.
-- Removing an override sends SetAutocastSpellSlot -1, which the 150 client refuses (the protocol thread, from the 150 exe); its attacks
-- read the slot byte of each attack packet, not that field, so the hammer's swings should still show (to confirm in game). Lightning Field's passive gives mana on each hammer hit (JayceStanceHammer).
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
  -- His run by his form and his speed.
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JayceRunSpeed", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  {Function = BBIncSpellLevel, Params = {SpellSlotOwnerVar = "Owner", SpellSlot = 3, SlotType = SpellSlots}},
  {Function = BBSetAttackSlots150, Params = {TargetVar = "Owner", Slot1 = 0, Slot2 = 1, CritSlot = 4}},
  {Function = BBSetVarInTable, Params = {DestVar = "HyperFlying", DestVarTable = "CharVars", SrcValue = 0}},
  {Function = BBSetVarInTable, Params = {DestVar = "HammerReady0", DestVarTable = "CharVars", SrcValue = 0}},
  {Function = BBSetVarInTable, Params = {DestVar = "HammerReady1", DestVarTable = "CharVars", SrcValue = 0}},
  {Function = BBSetVarInTable, Params = {DestVar = "HammerReady2", DestVarTable = "CharVars", SrcValue = 0}},
  {Function = BBSetVarInTable, Params = {DestVar = "GunReady0", DestVarTable = "CharVars", SrcValue = 0}},
  {Function = BBSetVarInTable, Params = {DestVar = "GunReady1", DestVarTable = "CharVars", SrcValue = 0}},
  {Function = BBSetVarInTable, Params = {DestVar = "GunReady2", DestVarTable = "CharVars", SrcValue = 0}},
}
-- Hyper Charge's shots (JayceHyperCharge counts them as they leave) deal its percentage of their damage where they land. A shot that never lands
-- is forgotten a second after the last one left.
CharOnHitUnitBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "HyperFlying", Src1VarTable = "CharVars", Value2 = 0, CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBGetGameTime, Params = {SecondsVar = "Now"}},
    {Function = BBMath, Params = {Src1Var = "Now", Src1Value = 0, Src2Var = "HyperShotAt", Src2VarTable = "CharVars", Src2Value = 0, DestVar = "Since", MathOp = MO_SUBTRACT}},
    {Function = BBIf, Params = {Src1Var = "Since", Value2 = 1, CompareOp = CO_LESS_THAN_OR_EQUAL}, SubBlocks = {
      {Function = BBMath, Params = {Src1Var = "DamageAmount", Src1Value = 0, Src2Var = "HyperScale", Src2VarTable = "CharVars", Src2Value = 0, DestVar = "DamageAmount", MathOp = MO_MULTIPLY}},
      {Function = BBMath, Params = {Src1Var = "HyperFlying", Src1VarTable = "CharVars", Src1Value = 0, Src2Value = 1, DestVar = "HyperFlying", DestVarTable = "CharVars", MathOp = MO_SUBTRACT}},
    }},
    {Function = BBElse, Params = {}, SubBlocks = {
      {Function = BBSetVarInTable, Params = {DestVar = "HyperFlying", DestVarTable = "CharVars", SrcValue = 0}},
    }},
  }},
}
CharOnDisconnectBuildingBlocks = {
  {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Owner", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
    SlotNumber = 6, SlotType = InventorySlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
    UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false}},
}
-- Hyper Charge's tooltip ("These attacks deal @Effect4Amount@% (@f1@) damage"): @f1@ is that percentage of his total attack damage, the number the
-- shots deal. Riot's 1.0.0.151 replays send it in Jayce's W slot (45.6 to 296 growing with his attack damage). Without this write the client shows 0.
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "WLevel" } },
  { Function = BBIf, Params = { Src1Var = "WLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "ShotPercent", SpellName = "JayceHyperCharge", Effect = 4, LevelVar = "WLevel" } },
    { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "TotalAD" } },
    { Function = BBMath, Params = { Src1Var = "TotalAD", Src2Var = "ShotPercent", Src1Value = 0, Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "ShotDamage" } },
    { Function = BBMath, Params = { Src1Var = "ShotDamage", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "ShotDamage" } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "ShotDamage", Index = 1, SlotNumber = 1, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  } },
}

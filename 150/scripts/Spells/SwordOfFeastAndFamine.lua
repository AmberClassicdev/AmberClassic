-- NOT RETAIL. Blade of the Ruined King's active (1.0.0.150): 150 physical damage plus 50% of the attack damage to the target champion, a heal
-- of the same amount, and 30% of its movement speed stolen for 2 seconds; 60 second cooldown. Numbers: the item's description in the 1.0.0.150 client text. Range: the spell's CastRange.
-- The same script is the slow the target wears (this buff's stats hook); SwordOfFeastAndFamineSelf is the speed the wielder gains.
-- Riot's replays (151, the item unchanged since 150): the cooldown first, then the damage, the slow, the SwordOfFeastAndFamineTransfuse
-- missile (extra slot 7, from the target to the wielder, its own MissileSpeed 800) and the speed; PirateCutlass_cas on the wielder;
-- SwordOfFeastAndFamineSelf is type 2 (CombatEnchancer). The heal waits for the missile (VampHeal.troy on the wielder when it lands,
-- the effect the Transfuse stub preloads): Spells/SwordOfFeastAndFamineTransfuse.lua, which reads the amount from CharVars.FeastHeal.
TargetExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 0, DestVar = "Slot0" } },
  { Function = BBIf, Params = { Src1Var = "Slot0", Value2 = "SwordOfFeastAndFamine", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 0, Src = 60, BroadcastEvent = false } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 1, DestVar = "Slot1" } },
  { Function = BBIf, Params = { Src1Var = "Slot1", Value2 = "SwordOfFeastAndFamine", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 1, Src = 60, BroadcastEvent = false } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 2, DestVar = "Slot2" } },
  { Function = BBIf, Params = { Src1Var = "Slot2", Value2 = "SwordOfFeastAndFamine", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 2, Src = 60, BroadcastEvent = false } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 3, DestVar = "Slot3" } },
  { Function = BBIf, Params = { Src1Var = "Slot3", Value2 = "SwordOfFeastAndFamine", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 3, Src = 60, BroadcastEvent = false } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 4, DestVar = "Slot4" } },
  { Function = BBIf, Params = { Src1Var = "Slot4", Value2 = "SwordOfFeastAndFamine", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 4, Src = 60, BroadcastEvent = false } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellName, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SpellSlotValue = 5, DestVar = "Slot5" } },
  { Function = BBIf, Params = { Src1Var = "Slot5", Value2 = "SwordOfFeastAndFamine", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 5, Src = 60, BroadcastEvent = false } },
  } },
  { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "TotalAD" } },
  { Function = BBMath, Params = { Src1Var = "TotalAD", Src1Value = 0, Src2Value = 0.5, DestVar = "Damage", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 150, DestVar = "Damage", MathOp = MO_ADD } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "PirateCutlass_cas.troy", Flags = 0, EffectIDVar = "CasterParticle", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0, DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = true } },
  { Function = BBSetVarInTable, Params = { DestVar = "FeastHeal", DestVarTable = "CharVars", SrcVar = "Damage" } },
  { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Target", DestVar = "TargetSpeed" } },
  { Function = BBMath, Params = { Src1Var = "TargetSpeed", Src1Value = 0, Src2Value = 0.3, DestVar = "Stolen", DestVarTable = "NextBuffVars", MathOp = MO_MULTIPLY } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "SwordOfFeastAndFamine", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "OwnerPos" } },
  { Function = BBSetSpell, Params = { SlotNumber = 7, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "SwordOfFeastAndFamineTransfuse", TargetVar = "Owner" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Owner", PosVar = "OwnerPos", EndPosVar = "OwnerPos", OverrideCastPosition = true, OverrideCastPosVar = "TargetPos", SlotNumber = 7, SlotType = ExtraSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SwordOfFeastAndFamineSelf", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "global_slow.troy", Flags = 0, EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", Delta = -0.3 } },
}

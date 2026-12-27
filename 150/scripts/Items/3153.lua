-- NOT RETAIL. Blade of the Ruined King (1.0.0.150). UNIQUE Passive: attacks deal 4% of the target's current Health as magic damage and
-- heal for half of it, at most 120 against minions. The active is the release's SwordOfFeastAndFamine (Spells/SwordOfFeastAndFamine.lua).
-- Numbers: the item's description in the 1.0.0.150 client text. The cap is read as a cap on the damage against any unit that is not a champion; the heal is half the damage before resistances.
-- UNIQUE: of two copies, the first to see a hit deals the damage and marks the time; the second finds the mark and does nothing.
ItemOnHitUnitBuildingBlocks = {
  { Function = BBGetTime, Params = { DestVar = "Now" } },
  { Function = BBIf, Params = { Src1Var = "RuinedKingHitAt", Src1VarTable = "CharVars", Src2Var = "Now", CompareOp = CO_EQUAL }, SubBlocks = {
  } },
  { Function = BBElseIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "RuinedKingHitAt", DestVarTable = "CharVars", SrcVar = "Now" } },
    { Function = BBGetPAROrHealth, Params = { DestVar = "Health", OwnerVar = "Target", Function = GetHealth, PARType = PAR_MANA } },
    { Function = BBMath, Params = { Src1Var = "Health", Src1Value = 0, Src2Value = 0.04, DestVar = "Damage", MathOp = MO_MULTIPLY } },
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_HERO }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 120, DestVar = "Damage", MathOp = MO_MIN } },
    } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0, DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PROC, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = true } },
    { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 0.5, DestVar = "Heal", MathOp = MO_MULTIPLY } },
    { Function = BBIncHealth, Params = { TargetVar = "Owner", HealerVar = "Owner", Delta = 0, DeltaVar = "Heal" } },
  } },
}
-- The tooltip's "150 (+@f1@)": half of total attack damage, what SwordOfFeastAndFamine adds, unrounded, as in Riot's 1.0.0.150/151 replays.
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "TooltipAttackDamage" } },
  { Function = BBMath, Params = { Src1Var = "TooltipAttackDamage", Src1Value = 0, Src2Value = 0.5, DestVar = "TooltipBonus", MathOp = MO_MULTIPLY } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "TooltipBonus", Index = 1, SlotNumber = 0, SlotNumberVar = "Slot", SlotType = InventorySlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Attacker" } },
}

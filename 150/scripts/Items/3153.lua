-- NOT RETAIL. Blade of the Ruined King (1.0.0.150). UNIQUE Passive: attacks deal 4% of the target's current Health as magic damage and
-- heal for half of it, at most 120 against minions. The active is the release's SwordOfFeastAndFamine (Spells/SwordOfFeastAndFamine.lua).
-- Numbers: the item description of patch 1.0.0.150 (wiki item page of that patch). The cap is read as a cap on the damage against any unit that is not a champion; the heal is half the damage before resistances.
ItemOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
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

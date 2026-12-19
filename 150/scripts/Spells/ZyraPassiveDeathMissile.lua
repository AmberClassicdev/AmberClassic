-- Zyra, Rise of the Thorns: the bolt (see ZyraPassiveDeathDisplay.lua). NOT RETAIL: written for Amberline.
BuffName = nil
BuffTextureName = nil
AutoBuffActivateEffect = nil
TargetExecuteBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Attacker", Src2Var = "Target", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
    { Function = BBGetLevel, Params = { TargetVar = "Attacker", DestVar = "HeroLevel" } },
    { Function = BBMath, Params = { Src1Var = "HeroLevel", Src1Value = 0, Src2Value = 25, DestVar = "Damage", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 100, DestVar = "Damage", MathOp = MO_ADD } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
        DamageVar = "Damage", DamageType = TRUE_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
        PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  } },
}

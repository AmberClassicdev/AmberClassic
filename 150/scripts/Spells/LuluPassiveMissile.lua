-- Lulu, Pix, Faerie Companion: one bolt (Data*ExtraSpell1: extra slot 0). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The three bolts deal 9 + 12 per two levels of Lulu (9 at 1, 105 at 17) + 15 % of her ability power, in thirds. Reconstruction: the
-- figures are RiotZed's 4.17 kit (MIT) and the release tooltip's range (9-105); no 150 file holds them.
BuffName = nil
TargetExecuteBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Attacker", Src2Var = "Target", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
    { Function = BBGetLevel, Params = { TargetVar = "Attacker", DestVar = "HeroLevel" } },
    { Function = BBMath, Params = { Src1Var = "HeroLevel", Src1Value = 0, Src2Value = 1, DestVar = "Steps", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "Steps", Src1Value = 0, Src2Value = 2, DestVar = "Steps", MathOp = MO_DIVIDE } },
    { Function = BBMath, Params = { Src1Var = "Steps", Src1Value = 0, Src2Value = 0, DestVar = "Steps", MathOp = MO_ROUNDDOWN } },
    { Function = BBMath, Params = { Src1Var = "Steps", Src1Value = 0, Src2Value = 12, DestVar = "Damage", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 9, DestVar = "Damage", MathOp = MO_ADD } },
    { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 3, DestVar = "Damage", MathOp = MO_DIVIDE } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PROC, PercentOfAttack = 1, SpellDamageRatio = 0.05,
        PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  } },
}

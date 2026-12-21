-- Zyra, Vine Lasher: Wildfire Zyra's plant's second attack (see ZyraGraspingPlant.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The same hit as ZyraGraspingPlantAttack.lua, where its sources are.
TargetExecuteBuildingBlocks = {
  { Function = BBGetPetOwner, Params = { PetVar = "Attacker", DestVar = "Zyra" } },
  { Function = BBIf, Params = { Src1Var = "Zyra", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBGetLevel, Params = { TargetVar = "Zyra", DestVar = "HeroLevel" } },
    { Function = BBMath, Params = { Src1Var = "HeroLevel", Src1Value = 0, Src2Value = 6, DestVar = "Damage", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 8, DestVar = "Damage", MathOp = MO_ADD } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "ZyraGraspingRoots", DataField = "Coefficient2" } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Zyra", CallForHelpAttackerVar = "Zyra", TargetVar = "Target", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
        SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBSetVarInTable, Params = { DestVar = "MoveSpeedMod", DestVarTable = "NextBuffVars", SrcValue = -0.3 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Zyra", BuffName = "ZyraGraspingPlantSlow",
        BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 2,
        BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = true, IsHiddenOnClient = false } },
  } },
}

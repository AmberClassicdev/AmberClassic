-- Zyra, Vine Lasher: a plant's shot (see ZyraThorn.lua / ZyraGraspingPlant.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The damage is Zyra's: 23 + 6.5 per level of hers (30 at least) + Coefficient2 * AP of the spell that grew the plant, magic.
-- Reconstruction: the base figures are the release tooltip's as RiotZed 4.17 (MIT) has them; no 150 file holds them. The halving of a
-- second plant's hit inside 1.3 s is not reproduced. The lasher also slows by 30 % for 2 s (ZyraGraspingPlantSlow).
TargetExecuteBuildingBlocks = {
  { Function = BBGetPetOwner, Params = { PetVar = "Attacker", DestVar = "Zyra" } },
  { Function = BBIf, Params = { Src1Var = "Zyra", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBGetLevel, Params = { TargetVar = "Zyra", DestVar = "HeroLevel" } },
    { Function = BBMath, Params = { Src1Var = "HeroLevel", Src1Value = 0, Src2Value = 6.5, DestVar = "Damage", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 23, DestVar = "Damage", MathOp = MO_ADD } },
    { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 30, DestVar = "Damage", MathOp = MO_MAX } },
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

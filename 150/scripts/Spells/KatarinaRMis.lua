-- NOT RETAIL. One Death Lotus dagger (1.0.0.150): a tenth of KatarinaR's whole-channel damage, Effect1 (+ Coefficient x ability power)
-- (+ Coefficient2 x bonus attack damage) of KatarinaR, as magic damage, and Grievous Wounds (GrievousWound, 3 s, 1.0.0.145 notes). The
-- globals are the 150 file's.
TargetExecuteBuildingBlocks = {
  -- Hidden on the client, as in Riot's 150/151 traffic: the adds that follow this spell are type 3, hidden (those of the Q are shown).
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "KatarinaQMarkSpellShieldCheck",
    BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1, Duration = 0.25,
    BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
  {Function = BBGetSpellEffect, Params = {DestVar = "DaggerBase", Effect = 1, SpellName = "KatarinaR"}},
  {Function = BBMath, Params = {Src1Var = "DaggerBase", Src1Value = 0, Src2Value = 10, DestVar = "DaggerBase", MathOp = MO_DIVIDE}},
  {Function = BBGetSpellCoefficient, Params = {DestVar = "APRatio", Coefficient = 1, SpellName = "KatarinaR"}},
  {Function = BBMath, Params = {Src1Var = "APRatio", Src1Value = 0, Src2Value = 10, DestVar = "APRatio", MathOp = MO_DIVIDE}},
  {Function = BBGetSpellCoefficient, Params = {DestVar = "ADRatio", Coefficient = 2, SpellName = "KatarinaR"}},
  {Function = BBMath, Params = {Src1Var = "ADRatio", Src1Value = 0, Src2Value = 10, DestVar = "ADRatio", MathOp = MO_DIVIDE}},
  {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Owner", DestVar = "TotalAD"}},
  {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseAD"}},
  {Function = BBMath, Params = {Src1Var = "TotalAD", Src2Var = "BaseAD", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_SUBTRACT}},
  {Function = BBMath, Params = {Src1Var = "BonusAD", Src2Var = "ADRatio", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "BonusAD", Src2Var = "DaggerBase", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD}},
  {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0,
    DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, SpellDamageRatioVar = "APRatio",
    PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
  -- The target's own, as in the 132 scripts: GrievousWound does nothing without it. Riot's daggers halved the regeneration (150/151).
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Target", BuffName = "Internal_50MS", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "GrievousWound", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
}
PreLoadBuildingBlocks = {
  {Function = BBPreloadSpell, Params = {Name = "katarinaqmarkspellshieldcheck"}},
  {Function = BBPreloadSpell, Params = {Name = "grievouswound"}},
  {Function = BBPreloadSpell, Params = {Name = "internal_50ms"}},
}

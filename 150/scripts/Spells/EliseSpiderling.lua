-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- A spiderling (the buff is on the spiderling; Elise is its caster). It has Effect1 (10/20/30/40) + Coefficient2 (0.1) of Elise's ability
-- power as attack damage (physical: the 150 tooltip does not name the type), Skittering Frenzy's Effect5 (5-25)% attack speed once
-- Elise has a rank in it and Effect2 (60-140)% more while it is active, and takes Effect4 (10-40)% less from area spells
-- (DAMAGESOURCE_SPELLAOE). It goes when Elise leaves Spider Form or dies: alive, it is readied again (see EliseR).
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Elise", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "RLevel" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 1, SpellName = "EliseR", LevelVar = "RLevel" } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 2, SpellName = "EliseR" } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Elise", DestVar = "AbilityPower" } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Extra" } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "Extra", Src2Value = 0, MathOp = MO_ADD, DestVar = "Damage" } },
  { Function = BBIncStat, Params = { Stat = IncFlatPhysicalDamageMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Damage" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Elise", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "WLevel" } },
  { Function = BBIf, Params = { Src1Var = "WLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Haste", Effect = 5, SpellName = "EliseSpiderW", LevelVar = "WLevel" } },
    { Function = BBIfHasBuff, Params = { OwnerVar = "Elise", BuffName = "EliseSpiderW" }, SubBlocks = {
      { Function = BBGetSpellEffect, Params = { DestVar = "Frenzy", Effect = 2, SpellName = "EliseSpiderW", LevelVar = "WLevel" } },
      { Function = BBMath, Params = { Src1Var = "Haste", Src1Value = 0, Src2Var = "Frenzy", Src2Value = 0, MathOp = MO_ADD, DestVar = "Haste" } },
    } },
    { Function = BBMath, Params = { Src1Var = "Haste", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "Haste" } },
    { Function = BBIncStat, Params = { Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Haste" } },
  } },
}
BuffOnPreDamageBuildingBlocks = {
  { Function = BBIf, Params = { CompareOp = CO_DAMAGE_SOURCETYPE_IS, Value1 = DAMAGESOURCE_SPELLAOE }, SubBlocks = {
    { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
    { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Elise", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "RLevel" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Reduction", Effect = 4, SpellName = "EliseR", LevelVar = "RLevel" } },
    { Function = BBMath, Params = { Src1Value = 100, Src2Var = "Reduction", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Kept" } },
    { Function = BBMath, Params = { Src1Var = "Kept", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "Kept" } },
    { Function = BBMath, Params = { Src1Var = "DamageAmount", Src1Value = 0, Src2Var = "Kept", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "DamageAmount" } },
  } },
}
BuffOnHitUnitBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Elise", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBIfHasBuff, Params = { OwnerVar = "Elise", BuffName = "EliseSpiderW" }, SubBlocks = {
        { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Elise", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "WLevel" } },
        { Function = BBGetSpellEffect, Params = { DestVar = "Heal", Effect = 1, SpellName = "EliseSpiderW", LevelVar = "WLevel" } },
        { Function = BBGetSpellCoefficient, Params = { DestVar = "HealRatio", Coefficient = 1, SpellName = "EliseSpiderW" } },
        { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Elise", DestVar = "HealAP" } },
        { Function = BBMath, Params = { Src1Var = "HealAP", Src1Value = 0, Src2Var = "HealRatio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "HealBonus" } },
        { Function = BBMath, Params = { Src1Var = "Heal", Src1Value = 0, Src2Var = "HealBonus", Src2Value = 0, MathOp = MO_ADD, DestVar = "Heal" } },
        { Function = BBIncHealth, Params = { TargetVar = "Elise", HealerVar = "Elise", Delta = 0, DeltaVar = "Heal" } },
      } },
    } },
  } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
  { Function = BBIf, Params = { Src1Var = "Elise", CompareOp = CO_IS_DEAD }, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBIfHasBuff, Params = { OwnerVar = "Elise", BuffName = "EliseR" }, SubBlocks = {
      
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Elise", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Elise", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "RLevel" } },
      { Function = BBIf, Params = { Src1Var = "RLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
        { Function = BBGetSpellEffect, Params = { DestVar = "MaxBrood", Effect = 5, SpellName = "EliseR", LevelVar = "RLevel" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Elise", AttackerVar = "Elise", BuffName = "EliseSpiderlingsReady", BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 0, MaxStackVar = "MaxBrood", NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      } },
    } },
    { Function = BBApplyDamage, Params = { TargetVar = "Owner", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 10000, DamageType = TRUE_DAMAGE, SourceDamageType = DAMAGESOURCE_INTERNALRAW, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  } },
}

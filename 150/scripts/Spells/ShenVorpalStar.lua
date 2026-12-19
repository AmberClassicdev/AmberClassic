-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only; it preloads ShenDestabilize, the mark).
-- Vorpal Blade: Effect1 (+ Coefficient x AP) magic damage, then the mark ShenDestabilize for Effect4 seconds. Allied champions that damage the
-- marked unit, by attack or spell, heal Effect2 (+ Effect3 percent of Shen's maximum health) over Effect5 seconds (ShenVorpalStarHeal, the
-- 1.0.0.132 heal buff: three ticks of LifeTapMod, at once and each second). If the blade kills, Shen heals 33% of that at once.
-- Sources: the 150 tooltip (game_spell_tooltip_ShenVorpalStar), Shen's patch history on the League of Legends wiki (V1.0.0.134: "If it deals
-- the killing blow it triggers 33% of the heal effect", "Allied damaging spells can now trigger the heal in addition to Shen's attacks",
-- "Cannot trigger itself"; the February 2012 hotfix: 1.5% of maximum health) and Shen's wiki page of 5 November 2012 (rev. 1450532).
TargetExecuteBuildingBlocks = {
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 1 } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio" } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0, DamageVar = "Damage",
    DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0, SpellDamageRatioVar = "Ratio",
    PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  -- The heal per tick: (Effect2 + Effect3% of Shen's maximum health) over Effect5 one-second ticks.
  { Function = BBGetSpellEffect, Params = { DestVar = "HealBase", Effect = 2 } },
  { Function = BBGetSpellEffect, Params = { DestVar = "HealPercent", Effect = 3 } },
  { Function = BBGetSpellEffect, Params = { DestVar = "HealTicks", Effect = 5 } },
  { Function = BBGetPAROrHealth, Params = { DestVar = "ShenMaxHealth", OwnerVar = "Owner", Function = GetMaxHealth, PARType = PAR_MANA } },
  { Function = BBMath, Params = { Src1Var = "ShenMaxHealth", Src2Var = "HealPercent", Src1Value = 0, Src2Value = 0, DestVar = "HealTotal", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "HealTotal", Src1Value = 0, Src2Value = 0.01, DestVar = "HealTotal", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "HealTotal", Src2Var = "HealBase", Src1Value = 0, Src2Value = 0, DestVar = "HealTotal", MathOp = MO_ADD } },
  { Function = BBMath, Params = { Src1Var = "HealTotal", Src2Var = "HealTicks", Src1Value = 0, Src2Value = 0, DestVar = "LifeTapMod", MathOp = MO_DIVIDE } },
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_DEAD }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "HealTotal", Src1Value = 0, Src2Value = 0.33, DestVar = "KillHeal", MathOp = MO_MULTIPLY } },
    { Function = BBIncHealth, Params = { TargetVar = "Owner", Delta = 0, DeltaVar = "KillHeal", HealerVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "MarkDuration", Effect = 4 } },
    { Function = BBSetVarInTable, Params = { DestVar = "LifeTapMod", DestVarTable = "NextBuffVars", SrcVar = "LifeTapMod" } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "ShenDestabilize", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "MarkDuration",
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadSpell, Params = { Name = "shenvorpalstarheal" } },
  { Function = BBPreloadSpell, Params = { Name = "shendestabilize" } },
  { Function = BBPreloadParticle, Params = { Name = "shen_vorpalstar_tar.troy" } },
}

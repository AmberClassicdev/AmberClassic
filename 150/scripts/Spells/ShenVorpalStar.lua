-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Vorpal Blade: Effect1 (+ Coefficient x AP) magic damage, then the mark ShenVorpalStar (this script's buff) for Effect4 seconds.
-- Riot's 1.0.0.151 traffic (replays, 630 casts; 151 changed nothing of Shen) marks with ShenVorpalStar, never ShenDestabilize (which the 150
-- stub preloads but no server packet shows): BuffAdd2 ShenVorpalStar on the target (combat dehancer, 5 s) with shen_vorpalStar_tar.troy and
-- shen_life_tap_tar_02.troy on it (bound to the target), and ShenVorpalStarHeal for 3.00 s on the ally that hits it. Allied champions that damage the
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
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "ShenVorpalStar", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "MarkDuration",
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
-- The mark (was ShenDestabilize.lua): an allied champion of Shen that damages the marked unit, by attack or spell, gets ShenVorpalStarHeal
-- (the 1.0.0.132 heal over time, LifeTapMod each second), which a later hit renews (Shen's wiki page of 5 November 2012: "with the duration
-- refreshing upon subsequent damage"). Shen's own blade lands before the mark, so it does not trigger it.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "LifeTapMod", RequiredVarTable = "InstanceVars" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "shen_vorpalStar_tar.troy", Flags = 0, EffectIDVar = "Star",
    EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "shen_life_tap_tar_02.troy", Flags = 0, EffectIDVar = "Tap",
    EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Star", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Tap", EffectIDVarTable = "InstanceVars" } },
}
BuffOnTakeDamageBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Shen" } },
  { Function = BBIf, Params = { Src1Var = "Attacker", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Attacker", Src2Var = "Shen", CompareOp = CO_SAME_TEAM }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "LifeTapMod", DestVarTable = "NextBuffVars", SrcVar = "LifeTapMod", SrcVarTable = "InstanceVars" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Attacker", AttackerVar = "Shen", BuffName = "ShenVorpalStarHeal", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Heal, MaxStack = 1, NumberOfStacks = 1, Duration = 2.9, BuffVarsTable = "NextBuffVars", TickRate = 0,
        CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
  } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadParticle, Params = { Name = "shen_life_tap_tar_02.troy" } },
  { Function = BBPreloadSpell, Params = { Name = "shenvorpalstarheal" } },
  { Function = BBPreloadSpell, Params = { Name = "shendestabilize" } },
  { Function = BBPreloadParticle, Params = { Name = "shen_vorpalstar_tar.troy" } },
}

-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- The Ki Strike attack (ShenWayOfTheNinjaAura makes it Shen's next attack). The attack's physical hit is the 1.0.0.132 script's (the base attack
-- damage as an attack); the bonus is 4 + 4 x level (+ 10% of bonus health) magic damage and 10 / 20 / 30 energy at levels 1 / 7 / 13 (Shen's
-- patch history on the League of Legends wiki, V1.0.0.134 and V1.0.0.143; Shen's wiki page of 5 November 2012, rev. 1450532: "restores
-- {{pp|3|10|20|30|1|7|13}} energy"). Then the passive waits 9 s (V1.0.0.140b) on ShenWayOfTheNinjaCooldown.
TargetExecuteBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_AI }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", PosVar = "Target", EffectName = "globalhit_red.troy", Flags = 0, TargetObjectVar = "Target",
      SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0,
      SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBGetStat, Params = { Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseDamage" } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0, DamageVar = "BaseDamage",
    DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_ATTACK, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 1,
    IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Level", Src1Value = 0, Src2Value = 4, DestVar = "KiDamage", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "KiDamage", Src1Value = 0, Src2Value = 4, DestVar = "KiDamage", MathOp = MO_ADD } },
  { Function = BBGetStat, Params = { Stat = GetFlatHPPoolMod, TargetVar = "Owner", DestVar = "BonusHealth" } },
  { Function = BBMath, Params = { Src1Var = "BonusHealth", Src1Value = 0, Src2Value = 0.1, DestVar = "HealthDamage", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "KiDamage", Src2Var = "HealthDamage", Src1Value = 0, Src2Value = 0, DestVar = "KiDamage", MathOp = MO_ADD } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0, DamageVar = "KiDamage",
    DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PROC, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 1,
    IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "Energy", SrcValue = 10 } },
  { Function = BBIf, Params = { Src1Var = "Level", Value2 = 7, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Energy", SrcValue = 20 } },
  } },
  { Function = BBIf, Params = { Src1Var = "Level", Value2 = 13, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Energy", SrcValue = 30 } },
  } },
  { Function = BBIncPAR, Params = { TargetVar = "Owner", Delta = 0, DeltaVar = "Energy", PARType = PAR_ENERGY } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Attacker", AttackerVar = "Attacker", BuffName = "ShenWayOfTheNinjaAura" } },
  -- The marker's BuffOnHitUnit runs after this on the same hit: it skips the hit that started the timer (CharVars KiStruckAt).
  { Function = BBGetGameTime, Params = { SecondsVar = "KiNow" } },
  { Function = BBSetVarInTable, Params = { DestVar = "KiStruckAt", DestVarTable = "CharVars", SrcVar = "KiNow" } },
  { Function = BBMath, Params = { Src1Var = "KiNow", Src1Value = 0, Src2Value = 9, DestVar = "KiReadyAt", DestVarTable = "CharVars", MathOp = MO_ADD } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Attacker", AttackerVar = "Attacker", BuffName = "ShenWayOfTheNinjaCooldown", BuffAddType = BUFF_STACKS_AND_RENEWS,
    StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 9, NumberOfStacks = 9, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
    CanMitigateDuration = false, IsHiddenOnClient = false } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadParticle, Params = { Name = "globalhit_red.troy" } },
  { Function = BBPreloadSpell, Params = { Name = "shenwayoftheninjacooldown" } },
}

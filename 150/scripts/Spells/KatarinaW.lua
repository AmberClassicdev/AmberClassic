-- NOT RETAIL. Sinister Steel, 1.0.0.150 (kit remade in 1.0.0.145). The globals are the 150 file's. Katarina strikes every enemy within
-- 400 (the 150 spell's own cast radius, as the wiki gives it) for KatarinaW Effect1 (+ Coefficient x ability power) (+ Coefficient2 x bonus
-- attack damage) magic damage. If a champion is hit she gains Effect2 percent movement speed for 1 s (1.0.0.145 notes).
-- The KatarinaW record is an instant cast (SpellData Flags bit 2), so the client does not play its AnimationName (Spell2) by itself: the
-- script plays it, unlocked and blended (Riot's own 1.0.0.150/151 replays: PlayAnimation "spell2" in the CastSpellAns's frame; RiotZed 4.17 traffic too). katarina_w_cas sits on
-- C_BUFFBONE_GLB_CENTER_LOC (same traffic).
-- Sandstorm Katarina (skin 6: DesertKatarina, the seventh skin mesh of Katarina.inibin) gets the _sand variants the 150 file preloads.
SelfExecuteBuildingBlocks = {
  {Function = BBPlayAnimation, Params = {AnimationName = "spell2", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = true, Lock = false}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", BoneName = "C_BUFFBONE_GLB_CENTER_LOC", EffectName = "katarina_w_cas.troy", Flags = 0, EffectIDVar = "Cast",
    TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
    FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 1}},
  {Function = BBGetSpellCoefficient, Params = {DestVar = "APRatio", Coefficient = 1}},
  {Function = BBGetSpellCoefficient, Params = {DestVar = "ADRatio", Coefficient = 2}},
  {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Owner", DestVar = "TotalAD"}},
  {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseAD"}},
  {Function = BBMath, Params = {Src1Var = "TotalAD", Src2Var = "BaseAD", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_SUBTRACT}},
  {Function = BBMath, Params = {Src1Var = "BonusAD", Src2Var = "ADRatio", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "BonusAD", Src2Var = "BaseDamage", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD}},
  {Function = BBSetVarInTable, Params = {DestVar = "HitHero", SrcValue = false}},
  {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "Owner", Range = 400,
    Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
    -- Hidden on the client, as in Riot's 150/151 traffic: the adds that follow this spell are type 12, hidden (those of the Q are shown).
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Unit", AttackerVar = "Owner", BuffName = "KatarinaQMarkSpellShieldCheck",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Damage, MaxStack = 1, NumberOfStacks = 1, Duration = 0.25,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
    {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
      DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, SpellDamageRatioVar = "APRatio",
      PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
    {Function = BBGetSkinID, Params = {UnitVar = "Owner", SkinIDVar = "KatarinaSkin"}},
    {Function = BBIf, Params = {Src1Var = "KatarinaSkin", Value2 = 6, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Unit", EffectName = "katarina_w_tar_sand.troy", Flags = 0, EffectIDVar = "Hit",
        TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
    {Function = BBElse, Params = {}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Unit", EffectName = "katarina_w_tar.troy", Flags = 0, EffectIDVar = "Hit",
        TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
    {Function = BBIf, Params = {Src1Var = "Unit", CompareOp = CO_IS_TYPE_HERO}, SubBlocks = {
      {Function = BBSetVarInTable, Params = {DestVar = "HitHero", SrcValue = true}},
    }},
  }},
  {Function = BBIf, Params = {Src1Var = "HitHero", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBGetSpellEffect, Params = {DestVar = "Haste", Effect = 2}},
    {Function = BBMath, Params = {Src1Var = "Haste", Src1Value = 0, Src2Value = 100, DestVar = "MoveSpeed", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE}},
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KatarinaWHaste", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 1, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  }},
}
PreLoadBuildingBlocks = {
  {Function = BBPreloadParticle, Params = {Name = "katarina_w_cas.troy"}},
  {Function = BBPreloadSpell, Params = {Name = "katarinaqmarkspellshieldcheck"}},
  {Function = BBPreloadParticle, Params = {Name = "katarina_w_tar_sand.troy"}},
  {Function = BBPreloadParticle, Params = {Name = "katarina_w_tar.troy"}},
  {Function = BBPreloadSpell, Params = {Name = "katarinawhaste"}},
}

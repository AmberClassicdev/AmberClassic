-- NOT RETAIL. Shock Blast's orb (1.0.0.150). On the first enemy it touches, or where its path ends, it explodes: every enemy within
-- JayceShockBlast's cast radius takes JayceShockBlast Effect2 (+ Coefficient x bonus attack damage) physical damage (150 tooltip).
-- The 150 missile's flags also admit allies and Jayce himself (AffectFriends without NotAffectSelf): only an enemy stops it here.
-- CharVars.JayceShockBlastDone (cleared by each cast) keeps the end of a flight that already exploded on a unit from exploding again.
TargetExecuteBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "Target", Src2Var = "Owner", CompareOp = CO_DIFFERENT_TEAM}, SubBlocks = {
    {Function = BBDestroyMissile, Params = {MissileIDVar = "MissileNetworkID"}},
    {Function = BBGetUnitPosition, Params = {UnitVar = "Target", PositionVar = "BlastPos"}},
    {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel}},
    {Function = BBSetVarInTable, Params = {DestVar = "JayceShockBlastDone", DestVarTable = "CharVars", SrcValue = true}},
    {Function = BBGetSpellEffect, Params = {DestVar = "Radius", DataField = "CastRadius", SpellName = "JayceShockBlast"}},
    {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 2, SpellName = "JayceShockBlast", LevelVar = "Level"}},
    {Function = BBGetSpellCoefficient, Params = {DestVar = "ADRatio", Coefficient = 1, SpellName = "JayceShockBlast"}},
    {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Owner", DestVar = "TotalAD"}},
    {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseAD"}},
    {Function = BBMath, Params = {Src1Var = "TotalAD", Src2Var = "BaseAD", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_SUBTRACT}},
    {Function = BBMath, Params = {Src1Var = "BonusAD", Src2Var = "ADRatio", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_MULTIPLY}},
    {Function = BBMath, Params = {Src1Var = "Damage", Src2Var = "BaseDamage", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD}},
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "BlastPos", EffectName = "jayce_range_q_xp.troy", Flags = 0,
      EffectIDVar = "Blast", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "BlastPos", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
      {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
    }},
  }},
}
SpellOnMissileEndBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "JayceShockBlastDone", Src1VarTable = "CharVars", Value2 = false, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel}},
    {Function = BBSetVarInTable, Params = {DestVar = "JayceShockBlastDone", DestVarTable = "CharVars", SrcValue = true}},
    {Function = BBGetSpellEffect, Params = {DestVar = "Radius", DataField = "CastRadius", SpellName = "JayceShockBlast"}},
    {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 2, SpellName = "JayceShockBlast", LevelVar = "Level"}},
    {Function = BBGetSpellCoefficient, Params = {DestVar = "ADRatio", Coefficient = 1, SpellName = "JayceShockBlast"}},
    {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Owner", DestVar = "TotalAD"}},
    {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseAD"}},
    {Function = BBMath, Params = {Src1Var = "TotalAD", Src2Var = "BaseAD", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_SUBTRACT}},
    {Function = BBMath, Params = {Src1Var = "BonusAD", Src2Var = "ADRatio", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_MULTIPLY}},
    {Function = BBMath, Params = {Src1Var = "Damage", Src2Var = "BaseDamage", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD}},
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "MissileEndPosition", EffectName = "jayce_range_q_xp.troy", Flags = 0,
      EffectIDVar = "Blast", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "MissileEndPosition", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
      {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
    }},
  }},
}

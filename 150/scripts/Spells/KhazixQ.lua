-- NOT RETAIL. Taste Their Fear, 1.0.0.150 (Kha'Zix released in 1.0.0.148). The globals are the 150 file's. KhazixQ Effect1
-- (+ Coefficient x bonus attack damage) physical damage, or Effect2 (+ Coefficient2 x bonus attack damage) when the target is isolated
-- (150 tooltip). Isolated: no other unit of the target's team within 500. No source gives the radius; 500 is the RiotZed public source's
-- (4.17, which it marks unknown). The isolation marker on nearby enemies (KhazixQSense, KhazixQAlone) is not written.
TargetExecuteBuildingBlocks = {
  {Function = BBSetVarInTable, Params = {DestVar = "Isolated", SrcValue = true}},
  {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Target", CenterVar = "Target", Range = 500,
    Flags = "AffectFriends AffectMinions AffectHeroes AffectTurrets ", IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "Unit", Src2Var = "Target", CompareOp = CO_NOT_EQUAL}, SubBlocks = {
      {Function = BBSetVarInTable, Params = {DestVar = "Isolated", SrcValue = false}},
    }},
  }},
  {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Owner", DestVar = "TotalAD"}},
  {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseAD"}},
  {Function = BBMath, Params = {Src1Var = "TotalAD", Src2Var = "BaseAD", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_SUBTRACT}},
  {Function = BBIf, Params = {Src1Var = "Isolated", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 2}},
    {Function = BBGetSpellCoefficient, Params = {DestVar = "Ratio", Coefficient = 2}},
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Target", EffectName = "khazix_q_alone_tar.troy", Flags = 0, EffectIDVar = "Hit",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 1}},
    {Function = BBGetSpellCoefficient, Params = {DestVar = "Ratio", Coefficient = 1}},
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Target", EffectName = "khazix_q_tar.troy", Flags = 0, EffectIDVar = "Hit",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBMath, Params = {Src1Var = "BonusAD", Src2Var = "Ratio", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "Damage", Src2Var = "BaseDamage", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD}},
  {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0,
    DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
    PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
}

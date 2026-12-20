-- NOT RETAIL. KhazixQLong: Taste Their Fear once Enlarged Claws is evolved (its range is the 150 file's, 375). Same script as KhazixQ.lua, with the
-- evolved hit particles of the 150 skin folder (khazix_q_evolved_tar.troy, khazix_q_evolved_alone_tar.troy).
-- NOT RETAIL. Taste Their Fear, 1.0.0.150 (Kha'Zix released in 1.0.0.148). The globals are the 150 file's. KhazixQ Effect1
-- (+ Coefficient x bonus attack damage) physical damage, or Effect2 (+ Coefficient2 x bonus attack damage) when the target is isolated
-- (150 tooltip). Isolated: no other unit of the target's team within 350 (the wiki's Kha'Zix patch history, V4.7: "Isolation radius increased to 500 from 350";
-- the RiotZed public source uses 500, the later value). Isolated enemies near Kha'Zix are marked for him (KhazixQAlone.lua).
-- Evolved Enlarged Claws (KhazixQLong, the same script): an isolated target also takes Effect3 percent of its missing health, at most
-- Effect4 against monsters (150 tooltip), counted before the hit.
TargetExecuteBuildingBlocks = {
  {Function = BBSetVarInTable, Params = {DestVar = "Isolated", SrcValue = true}},
  -- A monster's camp mates are neutral friends, which an area scan takes only with AffectNeutral (BbSpellTargeting.TeamOk): without
  -- it every monster read as isolated (Discord report of 20 December 2026: "His Q deals the passive damage regardless if there's 1 or more
  -- monsters"). A champion or minion target keeps the scan without it, so a nearby camp does not count as its ally.
  {Function = BBGetTeamID, Params = {TargetVar = "Target", DestVar = "IsolationTeam"}},
  {Function = BBIf, Params = {Src1Var = "IsolationTeam", Value2 = TEAM_NEUTRAL, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Target", CenterVar = "Target", Range = 350,
      Flags = "AffectFriends AffectNeutral AffectMinions AffectHeroes AffectTurrets ", IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
      {Function = BBIf, Params = {Src1Var = "Unit", Src2Var = "Target", CompareOp = CO_NOT_EQUAL}, SubBlocks = {
        {Function = BBSetVarInTable, Params = {DestVar = "Isolated", SrcValue = false}},
      }},
    }},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Target", CenterVar = "Target", Range = 350,
      Flags = "AffectFriends AffectMinions AffectHeroes AffectTurrets ", IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
      {Function = BBIf, Params = {Src1Var = "Unit", Src2Var = "Target", CompareOp = CO_NOT_EQUAL}, SubBlocks = {
        {Function = BBSetVarInTable, Params = {DestVar = "Isolated", SrcValue = false}},
      }},
    }},
  }},
  {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Owner", DestVar = "TotalAD"}},
  {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseAD"}},
  {Function = BBMath, Params = {Src1Var = "TotalAD", Src2Var = "BaseAD", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_SUBTRACT}},
  {Function = BBIf, Params = {Src1Var = "Isolated", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 2}},
    {Function = BBGetSpellCoefficient, Params = {DestVar = "Ratio", Coefficient = 2}},
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Target", EffectName = "khazix_q_evolved_alone_tar.troy", Flags = 0, EffectIDVar = "Hit",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 1}},
    {Function = BBGetSpellCoefficient, Params = {DestVar = "Ratio", Coefficient = 1}},
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Target", EffectName = "khazix_q_evolved_tar.troy", Flags = 0, EffectIDVar = "Hit",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBMath, Params = {Src1Var = "BonusAD", Src2Var = "Ratio", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "Damage", Src2Var = "BaseDamage", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD}},
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 0, DestVar = "Claws"}},
  {Function = BBIf, Params = {Src1Var = "Claws", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "Isolated", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBGetPAROrHealth, Params = {DestVar = "Health", OwnerVar = "Target", Function = GetHealth, PARType = PAR_MANA}},
      {Function = BBGetPAROrHealth, Params = {DestVar = "MaxHealth", OwnerVar = "Target", Function = GetMaxHealth, PARType = PAR_MANA}},
      {Function = BBMath, Params = {Src1Var = "MaxHealth", Src2Var = "Health", Src1Value = 0, Src2Value = 0, DestVar = "Missing", MathOp = MO_SUBTRACT}},
      {Function = BBGetSpellEffect, Params = {DestVar = "Percent", Effect = 3}},
      {Function = BBMath, Params = {Src1Var = "Missing", Src2Var = "Percent", Src1Value = 0, Src2Value = 0, DestVar = "Extra", MathOp = MO_MULTIPLY}},
      {Function = BBMath, Params = {Src1Var = "Extra", Src1Value = 0, Src2Value = 100, DestVar = "Extra", MathOp = MO_DIVIDE}},
      {Function = BBGetTeamID, Params = {TargetVar = "Target", DestVar = "TargetTeam"}},
      {Function = BBIf, Params = {Src1Var = "TargetTeam", Value2 = TEAM_NEUTRAL, CompareOp = CO_EQUAL}, SubBlocks = {
        {Function = BBGetSpellEffect, Params = {DestVar = "MonsterCap", Effect = 4}},
        {Function = BBIf, Params = {Src1Var = "Extra", Src2Var = "MonsterCap", CompareOp = CO_GREATER_THAN}, SubBlocks = {
          {Function = BBSetVarInTable, Params = {DestVar = "Extra", SrcVar = "MonsterCap"}},
        }},
      }},
      {Function = BBMath, Params = {Src1Var = "Damage", Src2Var = "Extra", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD}},
    }},
  }},
  {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0,
    DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
    PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
}

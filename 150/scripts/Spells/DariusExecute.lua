-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Noxian Guillotine: true damage to the target champion, 160/250/340 (Effect1) + 0.75 bonus attack damage,
-- 20% more per Hemorrhage stack on the target (Effect3), so double at five stacks. If it kills, the cooldown is refreshed
-- (DariusExecuteReset's particle). The 0.75 is a 2012 guide's tooltip text (mobafire.com build 219850, made 25 May 2012:
-- "160 / 250 / 340 (+0.75 per bonus attack damage) true damage"); the wiki's patch history lists no change to it before the V5.14
-- rework. The 150 tooltip's @f1@ is script-computed and the record's Coefficient (1.2) is not used.
TargetExecuteBuildingBlocks = {
  { Function = BBGetSpellEffect, Params = { DestVar = "BaseDamage", Effect = 1 } },
  { Function = BBGetSpellEffect, Params = { DestVar = "PerStack", Effect = 3 } },
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 0.75, MathOp = MO_MULTIPLY, DestVar = "Ratio" } },
  { Function = BBMath, Params = { Src1Var = "BaseDamage", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_ADD, DestVar = "Damage" } },
  { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Target", BuffName = "DariusHemo", DestVar = "Count" } },
  { Function = BBMath, Params = { Src1Var = "Count", Src1Value = 0, Src2Var = "PerStack", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
  { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "Bonus" } },
  { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVar = "Multiplier" } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "Multiplier", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Damage" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "darius_r_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "darius_r_tar_02.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "darius_r_tar_03.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "darius_r_blood_spatter_self.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
  { Function = BBApplyDamage, Params = { TargetVar = "Target", AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", Damage = 0, DamageVar = "Damage", DamageType = TRUE_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_DEAD }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DariusExecuteReset", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 0.25, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  } },
}

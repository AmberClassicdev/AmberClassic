-- NOT RETAIL. The hit of Olaf's axe, 1.0.0.150. The 1.0.0.132 script of this buff carries the 132 damage; the 150 data raised it. Same
-- shape as in 132 (the three olaf_axeThrow_tar effects, physical damage on the unit the axe passes through), with the numbers read from the
-- 150 OlafAxeThrow data: Effect1 + Coefficient2 x total attack damage (the 132 script used half the total attack damage, which is the 150
-- Coefficient2).
IsDeathRecapSource = true
local Fx = {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "olaf_axeThrow_tar.troy", Flags = 0, EffectIDVar = "a",
  TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
  FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}}
OnBuffActivateBuildingBlocks = {
  Fx,
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "olaf_axeThrow_tar_02.troy", Flags = 0, EffectIDVar = "a",
    TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
    FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "olaf_axeThrow_tar_03.troy", Flags = 0, EffectIDVar = "a",
    TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
    FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Attacker", Function = GetSlotSpellLevel}},
  {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 1, SpellName = "OlafAxeThrow", LevelVar = "Level"}},
  {Function = BBGetSpellCoefficient, Params = {DestVar = "ADRatio", Coefficient = 2, SpellName = "OlafAxeThrow"}},
  {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Attacker", DestVar = "TotalDamage"}},
  {Function = BBMath, Params = {Src1Var = "TotalDamage", Src2Var = "ADRatio", Src1Value = 0, Src2Value = 0, DestVar = "TotalDamage", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "BaseDamage", Src2Var = "TotalDamage", Src1Value = 0, Src2Value = 0, DestVar = "DamageToDeal", MathOp = MO_ADD}},
  {Function = BBApplyDamage, Params = {AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Owner", Damage = 0,
    DamageVar = "DamageToDeal", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
    PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
}

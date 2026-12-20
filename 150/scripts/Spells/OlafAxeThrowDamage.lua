-- NOT RETAIL. The hit of Olaf's axe, 1.0.0.150. The 1.0.0.132 script of this buff carries the 132 damage (Effect1 + half the total attack
-- damage). Same shape as in 132 (the three olaf_axeThrow_tar effects, physical damage on the unit the axe passes through). Damage: OlafAxeThrow
-- Effect1 (80-260 in the 150 data) + 100% of bonus attack damage, from the 1.0.0.135 notes ("Scaling changed to 1.0 per bonus attack damage
-- from 0.5"; Olaf's patch history on the League of Legends wiki and riftpatchnotes 1.0.0.135). The 150 file's Coefficient2 still reads 0.5,
-- the old ratio, so it is not used; the 150 tooltip shows the amount as a script value (@f1@).
IsDeathRecapSource = true
local Fx = {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "olaf_axeThrow_tar.troy", Flags = 0, EffectIDVar = "a",
  TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
  FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}}
OnBuffActivateBuildingBlocks = {
  Fx,
  -- Pentakill Olaf (skin 4, Olaf_pentakill.skn): the 150 stub preloads olaf_pentakill_axethrow_tar_02 beside olaf_axethrow_tar_02. No replay
  -- has a skin 4 Olaf; the swap follows the stub (a choice). The stub of OlafAxeThrow also preloads Olaf_Pentakill_Q_Cymbal, which has no base
  -- counterpart and no source for where it goes: not drawn.
  {Function = BBGetSkinID, Params = {UnitVar = "Attacker", SkinIDVar = "OlafSkin150"}},
  {Function = BBIf, Params = {Src1Var = "OlafSkin150", Value2 = 4, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "olaf_pentakill_axeThrow_tar_02.troy", Flags = 0, EffectIDVar = "a",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "olaf_axeThrow_tar_02.troy", Flags = 0, EffectIDVar = "a",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "olaf_axeThrow_tar_03.troy", Flags = 0, EffectIDVar = "a",
    TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
    FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Attacker", Function = GetSlotSpellLevel}},
  {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 1, SpellName = "OlafAxeThrow", LevelVar = "Level"}},
  {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Attacker", DestVar = "TotalDamage"}},
  {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Attacker", DestVar = "BaseAD"}},
  {Function = BBMath, Params = {Src1Var = "TotalDamage", Src2Var = "BaseAD", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_SUBTRACT}},
  {Function = BBMath, Params = {Src1Var = "BaseDamage", Src2Var = "BonusAD", Src1Value = 0, Src2Value = 0, DestVar = "DamageToDeal", MathOp = MO_ADD}},
  {Function = BBApplyDamage, Params = {AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Owner", Damage = 0,
    DamageVar = "DamageToDeal", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
    PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
}

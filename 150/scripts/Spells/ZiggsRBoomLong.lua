-- Ziggs, Mega Inferno Bomb: the bomb of a longer throw (see ZiggsR.lua); the landing is ZiggsRBoom.lua's, word for word.
-- Ziggs, Mega Inferno Bomb: the bomb's landing (see ZiggsR.lua). NOT RETAIL: written for Amberline.
-- The outer blast radius, 550, is a Reconstruction (the release's ZiggsR data gives CastRadiusSecondary the inner radius, 250).
-- Skin: where the 1.0.0.150 client has a "_pool" effect of the same name, Pool Party Ziggs (skin 3 of the character file) gets it;
-- Mad Scientist Ziggs (skin 1) gets ZiggsR_Nova_scientist (preloaded by the 150 ZiggsRBoom stub).
TargetExecuteBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "Center" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ZiggsSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZiggsSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Center", EffectName = "ZiggsR_Nova_pool.troy", Flags = 0,
        EffectIDVar = "Particle", TargetObjectVar = "Nothing", TargetPosVar = "Center", SpecificUnitOnlyVar = "Nothing",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "ZiggsSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Center", EffectName = "ZiggsR_Nova_scientist.troy", Flags = 0,
        EffectIDVar = "Particle", TargetObjectVar = "Nothing", TargetPosVar = "Center", SpecificUnitOnlyVar = "Nothing",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Center", EffectName = "ZiggsR_nova.troy", Flags = 0,
        EffectIDVar = "Particle", TargetObjectVar = "Nothing", TargetPosVar = "Center", SpecificUnitOnlyVar = "Nothing",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Inner", SpellName = "ZiggsR", DataField = "CastRadius" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Outer", SpellName = "ZiggsR", Effect = 2 } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "Center", Range = 550,
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "ZiggsR", Effect = 1 } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "ZiggsR", DataField = "Coefficient" } },
    { Function = BBGetUnitPosition, Params = { UnitVar = "Unit", PositionVar = "UnitPos" } },
    { Function = BBDistanceBetweenPoints, Params = { DestVar = "Away", Point1Var = "UnitPos", Point2Var = "Center" } },
    { Function = BBIf, Params = { Src1Var = "Away", Src2Var = "Inner", CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "Outer", Src1Value = 0, Src2Value = 0.01, DestVar = "Scale", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "Damage", Src2Var = "Scale", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "Ratio", Src2Var = "Scale", Src1Value = 0, Src2Value = 0, DestVar = "Ratio", MathOp = MO_MULTIPLY } },
    } },
    { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "ZiggsR_tar.troy", Flags = 0, EffectIDVar = "Hit",
        TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true } },
  } },
}

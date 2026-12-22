-- Ziggs, Hexplosive Minefield: one small mine's flight; where it lands the mine opens (see ZiggsE.lua). NOT RETAIL: written for Amberline.
-- Skin: where the 1.0.0.150 client has a "_pool" effect of the same name, Pool Party Ziggs (skin 3 of the character file) gets it.
-- A mine that lands where nobody can walk (a wall, a turret's footprint) does not open: it bursts at once, without the lying mine. Riot's
-- 1.0.0.151 traffic: of 1296 mines, the 1213 that opened all landed on walkable cells, and the 83 that burst as they landed all in a wall (69) or
-- against a turret (14). The burst (ZiggsEMine) goes out first, then ZiggsQ_tar on every unit within 135 (hit from 54 to 134, not at 153 and more). It
-- deals the mine's full damage, or 40 % on a unit already hit, and slows it for 1.5 s, as a lying mine does (damage and buff packets of the nine
-- landings that hit someone).
local Hit = {
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "ZiggsE", Effect = 1, LevelVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "ZiggsE", DataField = "Coefficient" } },
  { Function = BBIfHasBuff, Params = { OwnerVar = "Unit", AttackerVar = "Attacker", BuffName = "ZiggsESubsequent" }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 0.4, DestVar = "Damage", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "Ratio", Src1Value = 0, Src2Value = 0.4, DestVar = "Ratio", MathOp = MO_MULTIPLY } },
  } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "ZiggsQ_tar.troy", Flags = 0, EffectIDVar = "Hit",
      TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Unit", Damage = 0,
      DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
      SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Slow", SpellName = "ZiggsE", Effect = 2, LevelVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Slow", Src1Value = 0, Src2Value = -0.01, DestVar = "MoveSpeedMod", DestVarTable = "NextBuffVars",
      MathOp = MO_MULTIPLY } },
  { Function = BBGetSpellEffect, Params = { DestVar = "SlowTime", SpellName = "ZiggsE", Effect = 4, LevelVar = "Level" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Attacker", BuffName = "ZiggsESlow",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
      DurationVar = "SlowTime", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = true, IsHiddenOnClient = false } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Window", SpellName = "ZiggsE", Effect = 3, LevelVar = "Level" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Attacker", BuffName = "ZiggsESubsequent",
      BuffAddType = BUFF_RENEW_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
      DurationVar = "Window", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
}
local Boom = {
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "ZiggsSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZiggsSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Spot", EffectName = "ZiggsEMine_pool.troy", Flags = 0,
        EffectIDVar = "Particle", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
        SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Spot", EffectName = "ZiggsEMine.troy", Flags = 0,
        EffectIDVar = "Particle", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
        SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
}
TargetExecuteBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "Spot" } },
  { Function = BBIsPathable, Params = { DestPosVar = "Spot", ResultVar = "Open" } },
  { Function = BBIf, Params = { Src1Var = "Open", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ZiggsSkin" } },
    { Function = BBIf, Params = { Src1Var = "ZiggsSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Spot", EffectName = "ZiggsE_mis_mineopen_pool.troy", Flags = 0,
          EffectIDVar = "Particle", TargetObjectVar = "Nothing", TargetPosVar = "Spot", SpecificUnitOnlyVar = "Nothing",
          SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
          FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Spot", EffectName = "ZiggsE_mis_mineopen.troy", Flags = 0,
          EffectIDVar = "Particle", TargetObjectVar = "Nothing", TargetPosVar = "Spot", SpecificUnitOnlyVar = "Nothing",
          SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
          FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Life", SpellName = "ZiggsE", Effect = 3 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "ZiggsEMine",
        BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
        DurationVar = "Life", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Boom },
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "Spot", Range = 135,
        Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = Hit },
  } },
}

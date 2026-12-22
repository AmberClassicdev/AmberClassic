-- Nautilus, Riptide (E), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Explosions ripple out from Nautilus three times. Each explosion deals Effect1 + Coefficient * AP magic damage to the enemies it reaches and
-- slows them by Effect2 %, the slow fading over 2 s (NautilusSplashZoneSlow); an enemy a further explosion reaches takes Effect3 % of the
-- damage (NautilusSplashZoneHit marks the first). Reconstruction: the three waves reach a third, two thirds and all of the CastRadius around
-- the point Nautilus cast from, 0.28 s apart (the time NautilusSplashZoneSplash, ExtraSpell3, takes to fly 125 units at its 450: the
-- carrier whose passage set off the further waves on Riot's 4.17 server, RiotZed's kit.nautilus.e-traffic), so an enemy close to him is hit three times and one at the edge once; the release text says
-- three explosions and the half damage of further hits, not their timing or rings.
-- Each wave shows a ring of 8, 9 and 10 Nautilus_E_impact.troy geysers round Nautilus (the counts of the same notes; the ring's radius,
-- 0.8 of the wave's reach, is a choice) and Nautilus_E_impact_unit_tar.troy on every unit it hits (preloaded by the 150 stub).
-- Skins: the 1.0.0.150 stub preloads a variant of these effects per skin; the server picks it by BBGetSkinID (index of the character file:
-- 1 nautilus_Submarine = _submarine, 2 nautilus_Subterranean = _terranian, 3 nautilus_astronaut = _Astro). A skin without a variant keeps the base name.
SelfExecuteBuildingBlocks = {
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Center", PositionVarTable = "NextBuffVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Wave", DestVarTable = "NextBuffVars", SrcValue = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "NautilusSplashZone",
      BuffAddType = BUFF_STACKS_AND_OVERLAPS, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 3, NumberOfStacks = 1,
      Duration = 0.6, BuffVarsTable = "NextBuffVars", TickRate = 0.28, CanMitigateDuration = false, IsHiddenOnClient = true } },
}
local Wave = {
  { Function = BBMath, Params = { Src1Var = "Wave", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, DestVar = "Wave",
      DestVarTable = "InstanceVars", MathOp = MO_ADD } },
  { Function = BBSetVarInTable, Params = { DestVar = "Center", SrcVar = "Center", SrcVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", SrcVar = "Level", SrcVarTable = "InstanceVars" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Radius", SpellName = "NautilusSplashZone", DataField = "CastRadius" } },
  { Function = BBMath, Params = { Src1Var = "Radius", Src2Var = "Wave", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0,
      DestVar = "Reach", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 3, DestVar = "Reach", MathOp = MO_DIVIDE } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBMath, Params = { Src1Var = "Wave", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 7, DestVar = "Count", MathOp = MO_ADD } },
  { Function = BBMath, Params = { Src1Value = 360, Src2Var = "Count", Src2Value = 0, DestVar = "Turn", MathOp = MO_DIVIDE } },
  { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 0.8, DestVar = "Ring", MathOp = MO_MULTIPLY } },
  { Function = BBSetVarInTable, Params = { DestVar = "Angle", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Drawn", SrcValue = 0 } },
  { Function = BBWhile, Params = { Src1Var = "Drawn", Src2Var = "Count", CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Ring", OffsetAngle = 0, OffsetAngleVar = "Angle", PositionVar = "Geyser" } },
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "NautilusSkin" } },
    { Function = BBIf, Params = { Src1Var = "NautilusSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Geyser", EffectName = "Nautilus_Astro_E_impact.troy", Flags = 0,
          EffectIDVar = "Particle", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
          UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
          SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Geyser", EffectName = "Nautilus_E_Impact.troy", Flags = 0,
          EffectIDVar = "Particle", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
          UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
          SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBMath, Params = { Src1Var = "Angle", Src1Value = 0, Src2Var = "Turn", Src2Value = 0, DestVar = "Angle", MathOp = MO_ADD } },
    { Function = BBMath, Params = { Src1Var = "Drawn", Src1Value = 0, Src2Value = 1, DestVar = "Drawn", MathOp = MO_ADD } },
  } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Center", Range = 0, RangeVar = "Reach",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "NautilusSplashZone", Effect = 1, LevelVar = "Level" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "NautilusSplashZone", DataField = "Coefficient" } },
    { Function = BBIfHasBuff, Params = { OwnerVar = "Unit", AttackerVar = "Owner", BuffName = "NautilusSplashZoneHit" }, SubBlocks = {
      { Function = BBGetSpellEffect, Params = { DestVar = "Further", SpellName = "NautilusSplashZone", Effect = 3, LevelVar = "Level" } },
      { Function = BBMath, Params = { Src1Var = "Further", Src1Value = 0, Src2Value = 0.01, DestVar = "Further", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "Damage", Src2Var = "Further", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "Ratio", Src2Var = "Further", Src1Value = 0, Src2Value = 0, DestVar = "Ratio", MathOp = MO_MULTIPLY } },
    } },
    { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_E_impact_unit_tar.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "NautilusSplashZoneHit",
        BuffAddType = BUFF_RENEW_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1,
        BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Slow", SpellName = "NautilusSplashZone", Effect = 2, LevelVar = "Level" } },
    { Function = BBMath, Params = { Src1Var = "Slow", Src1Value = 0, Src2Value = -0.01, DestVar = "MoveSpeedMod", DestVarTable = "NextBuffVars",
        MathOp = MO_MULTIPLY } },
    { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "NautilusSplashZoneSlow",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 2,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = true, IsHiddenOnClient = false } },
    } },
  } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Center", RequiredVarTable = "InstanceVars" } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Wave },
}
-- The further waves run on the buff's own TickRate (0.28 s), not on a BBExecutePeriodically: a periodic is only tested on the holder's
-- quarter-second pass (Riot 150 replays), and Riot's waves are not on that pass (1.0.0.151 spectator replays: Nautilus_E_Impact.troy
-- 0.29 s and 0.58 s after the first ring, every cast).
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Wave", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_LESS_THAN }, SubBlocks = Wave },
}

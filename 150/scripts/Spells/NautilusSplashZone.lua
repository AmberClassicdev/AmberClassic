-- Nautilus, Riptide (E), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Explosions ripple out from Nautilus three times. Each explosion deals Effect1 + Coefficient * AP magic damage to the enemies it reaches and
-- slows them by Effect2 %, the slow fading over 2 s (NautilusSplashZoneSlow); an enemy a further explosion reaches takes Effect3 % of the
-- damage (NautilusSplashZoneHit marks the first; half of the first damage on all further hits but one in the replay below).
-- The waves, measured on the 76 casts of the 1.0.0.151 replay 079770ba (nothing in the 151 notes on this spell): all three stand on the point
-- 25 in front of where Nautilus cast from. The first strikes every enemy within 350, the second those from 200 to 450, the third those from
-- 325 to 575 (minions and monsters at rest: one of 158 hits outside these bounds), 0.29 s apart.
-- Each shows its ring of Nautilus_E_impact.troy geysers, 8 at 200, 9 at 325 and 10 at 450, at fixed places on the map (the first to the north,
-- then clockwise, whichever way Nautilus faces), and Nautilus_E_impact_unit_tar.troy on every unit it hits.
-- Skins: the 1.0.0.150 stub preloads a variant of these effects per skin; the server picks it by BBGetSkinID (index of the character file:
-- 1 nautilus_Submarine = _submarine, 2 nautilus_Subterranean = _terranian, 3 nautilus_astronaut = _Astro). A skin without a variant keeps the base name.
SelfExecuteBuildingBlocks = {
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 25, OffsetAngle = 0, PositionVar = "Center", PositionVarTable = "NextBuffVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Wave", DestVarTable = "NextBuffVars", SrcValue = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "NautilusSplashZone",
      BuffAddType = BUFF_STACKS_AND_OVERLAPS, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 3, NumberOfStacks = 1,
      Duration = 0.6, BuffVarsTable = "NextBuffVars", TickRate = 0.28, CanMitigateDuration = false, IsHiddenOnClient = true } },
}
local Geyser = {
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
}
local Ring1 = {
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = 0, y = 0, z = 200 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = 141.4, y = 0, z = 141.4 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = 200, y = 0, z = 0 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = 141.4, y = 0, z = -141.4 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = 0, y = 0, z = -200 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = -141.4, y = 0, z = -141.4 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = -200, y = 0, z = 0 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = -141.4, y = 0, z = 141.4 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
}
local Ring2 = {
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = 0, y = 0, z = 325 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = 208.9, y = 0, z = 249 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = 320.1, y = 0, z = 56.4 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = 281.5, y = 0, z = -162.5 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = 111.2, y = 0, z = -305.4 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = -111.2, y = 0, z = -305.4 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = -281.5, y = 0, z = -162.5 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = -320.1, y = 0, z = 56.4 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = -208.9, y = 0, z = 249 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
}
local Ring3 = {
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = 0, y = 0, z = 450 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = 264.5, y = 0, z = 364.1 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = 428, y = 0, z = 139.1 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = 428, y = 0, z = -139.1 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = 264.5, y = 0, z = -364.1 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = 0, y = 0, z = -450 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = -264.5, y = 0, z = -364.1 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = -428, y = 0, z = -139.1 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = -428, y = 0, z = 139.1 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
  { Function = BBSetVarInTable, Params = { DestVar = "Geyser", SrcVar = "Center" } },
  { Function = BBModifyPosition, Params = { PositionVar = "Geyser", x = -264.5, y = 0, z = 364.1 } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Geyser },
}
local Wave = {
  { Function = BBMath, Params = { Src1Var = "Wave", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, DestVar = "Wave",
      DestVarTable = "InstanceVars", MathOp = MO_ADD } },
  { Function = BBSetVarInTable, Params = { DestVar = "Center", SrcVar = "Center", SrcVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", SrcVar = "Level", SrcVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBIf, Params = { Src1Var = "Wave", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Inner", SrcValue = 0 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Reach", SrcValue = 350 } },
    { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Ring1 },
  } },
  { Function = BBIf, Params = { Src1Var = "Wave", Src1VarTable = "InstanceVars", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Inner", SrcValue = 200 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Reach", SrcValue = 450 } },
    { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Ring2 },
  } },
  { Function = BBIf, Params = { Src1Var = "Wave", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Inner", SrcValue = 325 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Reach", SrcValue = 575 } },
    { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Ring3 },
  } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Center", Range = 0, RangeVar = "Reach",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBDistanceBetweenObjectAndPoint, Params = { DestVar = "Away", ObjectVar = "Unit", PointVar = "Center" } },
    { Function = BBIf, Params = { Src1Var = "Away", Src2Var = "Inner", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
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

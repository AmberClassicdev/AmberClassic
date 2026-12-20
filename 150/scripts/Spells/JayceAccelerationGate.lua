-- NOT RETAIL. Acceleration Gate, 1.0.0.150 (Jayce released in 1.0.0.140). The globals are the 150 file's. Jayce sets a gate at the clicked
-- point (at most the spell's cast range away) for Effect2 seconds; allied champions who pass through it gain Effect1 percent movement speed
-- that fades over Effect5 seconds (150 tooltip; JayceAcceleratorChampionBuff). A Shock Blast fired through it is faster, flies farther and
-- deals Effect4 percent more damage (JayceShockBlastMis.lua, JayceShockBlastWallMis.lua).
-- The gate is a line 712.5 wide across Jayce's aim. The 150 files give no width; Riot's 1.0.0.151 server (replays of 151 games; Jayce has no
-- change in 151) laid the gate as a row of hidden detector units (JayceAcceleratorDetector, 4 s) 37.5 apart spanning 712.5 across the aim.
-- Here the row is the line test below, without the units (the search circle, 460, covers the line's ends and the 100 of the test); the haste
-- buff has type CombatEnchancer, the type that server sent. The gate is this script's buff on Jayce:
-- CharVars keep its centre (JayceGatePos), the point Jayce cast from (JayceGateFrom, which sets the line's direction) and its rank
-- (JayceGateLevel) for the orb. An allied champion within 100 of the line gets the haste (the RiotZed distance), tested by the non-retail
-- BBGateCrossing150 at each buff update. The effects are those the RiotZed source records from 4.16 traffic: the green gate for Jayce's team
-- and the red one for the other, on the "bottom" bone, turned along the cast; the start sound turned the other way; the end gate and end
-- sound when it closes.
-- The cast plays ranged_spell3 unlocked and blended, as Riot's 4.16 server did for every gate (RiotZed kit.jayce.e-gate-effects-416:
-- PlayAnimation flags 0), on top of the clip the client takes from the cast record.
-- Full Metal Jayce (skin 1) gets the _skn1 twin of an effect where the 150 files have one (the 150 file of the spell preloads both).
SelfExecuteBuildingBlocks = {
  {Function = BBPlayAnimation, Params = {AnimationName = "ranged_spell3", TargetVar = "Owner", Blend = true, Lock = false}},
  {Function = BBGetCastSpellTargetPos, Params = {DestVar = "TargetPos"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Reach", DataField = "CastRange"}},
  {Function = BBDistanceBetweenObjectAndPoint, Params = {DestVar = "Distance", ObjectVar = "Owner", PointVar = "TargetPos"}},
  {Function = BBFaceDirection, Params = {TargetVar = "Owner", LocationVar = "TargetPos"}},
  {Function = BBIf, Params = {Src1Var = "Distance", Src2Var = "Reach", CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBGetPointByUnitFacingOffset, Params = {UnitVar = "Owner", Distance = 0, DistanceVar = "Reach", OffsetAngle = 0, PositionVar = "TargetPos"}},
    {Function = BBSetVarInTable, Params = {DestVar = "Distance", SrcVar = "Reach"}},
  }},
  {Function = BBMath, Params = {Src1Var = "Distance", Src1Value = 0, Src2Value = 100, DestVar = "Beyond", MathOp = MO_ADD}},
  {Function = BBGetPointByUnitFacingOffset, Params = {UnitVar = "Owner", Distance = 0, DistanceVar = "Beyond", OffsetAngle = 0, PositionVar = "GateAim",
    PositionVarTable = "NextBuffVars"}},
  {Function = BBGetUnitPosition, Params = {UnitVar = "Owner", PositionVar = "GateFrom", PositionVarTable = "NextBuffVars"}},
  {Function = BBSetVarInTable, Params = {DestVar = "GatePos", DestVarTable = "NextBuffVars", SrcVar = "TargetPos"}},
  {Function = BBSetVarInTable, Params = {DestVar = "JayceGatePos", DestVarTable = "CharVars", SrcVar = "TargetPos"}},
  {Function = BBSetVarInTable, Params = {DestVar = "JayceGateFrom", DestVarTable = "CharVars", SrcVar = "GateFrom", SrcVarTable = "NextBuffVars"}},
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "JayceGateLevel", DestVarTable = "CharVars", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION,
    SlotType = SpellSlots, OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Speed", Effect = 1}},
  {Function = BBMath, Params = {Src1Var = "Speed", Src1Value = 0, Src2Value = 100, DestVar = "Speed", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE}},
  {Function = BBGetSpellEffect, Params = {DestVar = "SpeedTime", DestVarTable = "NextBuffVars", Effect = 5}},
  {Function = BBGetSpellEffect, Params = {DestVar = "GateTime", Effect = 2}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JayceAccelerationGate", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "GateTime",
    BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
}
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "GatePos", RequiredVarTable = "InstanceVars"}},
  {Function = BBRequireVar, Params = {RequiredVar = "GateAim", RequiredVarTable = "InstanceVars"}},
  {Function = BBRequireVar, Params = {RequiredVar = "GateFrom", RequiredVarTable = "InstanceVars"}},
  {Function = BBGetTeamID, Params = {TargetVar = "Owner", DestVar = "Team"}},
  {Function = BBGetSkinID, Params = {UnitVar = "Owner", SkinIDVar = "JayceSkin"}},
  {Function = BBIf, Params = {Src1Var = "JayceSkin", Value2 = 1, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "GatePos", PosVarTable = "InstanceVars",
      EffectName = "jayce_accel_gate_start_skn1.troy", EffectNameForOtherTeam = "jayce_accel_gate_start_red_skn1.troy", Flags = 0, BoneName = "bottom",
      EffectIDVar = "Gate", EffectIDVarTable = "InstanceVars", EffectID2Var = "GateRed", EffectID2VarTable = "InstanceVars",
      OrientTowardsVar = "GateAim", OrientTowardsVarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner",
      SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "Team", FOWVisibilityRadius = 0,
      SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "GatePos", PosVarTable = "InstanceVars",
      EffectName = "jayce_accel_gate_start.troy", EffectNameForOtherTeam = "jayce_accel_gate_start_red.troy", Flags = 0, BoneName = "bottom",
      EffectIDVar = "Gate", EffectIDVarTable = "InstanceVars", EffectID2Var = "GateRed", EffectID2VarTable = "InstanceVars",
      OrientTowardsVar = "GateAim", OrientTowardsVarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner",
      SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "Team", FOWVisibilityRadius = 0,
      SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "GatePos", PosVarTable = "InstanceVars",
    EffectName = "jayce_accel_gate_start_sound.troy", Flags = 0, BoneName = "bottom", EffectIDVar = "Sound", EffectIDVarTable = "InstanceVars",
    OrientTowardsVar = "GateFrom", OrientTowardsVarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner",
    SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Gate", EffectIDVarTable = "InstanceVars"}},
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Sound", EffectIDVarTable = "InstanceVars"}},
  {Function = BBGetTeamID, Params = {TargetVar = "Owner", DestVar = "Team"}},
  {Function = BBGetSkinID, Params = {UnitVar = "Owner", SkinIDVar = "JayceSkin"}},
  {Function = BBIf, Params = {Src1Var = "JayceSkin", Value2 = 1, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "GatePos", PosVarTable = "InstanceVars",
      EffectName = "jayce_accel_gate_end_skn1.troy", EffectNameForOtherTeam = "jayce_accel_gate_end_red_skn1.troy", Flags = 0, BoneName = "bottom",
      EffectIDVar = "End", OrientTowardsVar = "GateAim", OrientTowardsVarTable = "InstanceVars", TargetObjectVar = "Nothing",
      SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "Team",
      FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "GatePos", PosVarTable = "InstanceVars",
      EffectName = "jayce_accel_gate_end.troy", EffectNameForOtherTeam = "jayce_accel_gate_end_red.troy", Flags = 0, BoneName = "bottom",
      EffectIDVar = "End", OrientTowardsVar = "GateAim", OrientTowardsVarTable = "InstanceVars", TargetObjectVar = "Nothing",
      SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "Team",
      FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "GatePos", PosVarTable = "InstanceVars",
    EffectName = "jayce_accel_gate_end_sound.troy", Flags = 0, BoneName = "bottom", EffectIDVar = "EndSound", TargetObjectVar = "Nothing",
    SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0,
    SendIfOnScreenOrDiscard = false}},
}
BuffOnUpdateActionsBuildingBlocks = {
  {Function = BBSetVarInTable, Params = {DestVar = "GatePos", SrcVar = "GatePos", SrcVarTable = "InstanceVars"}},
  {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "GatePos", Range = 460, Flags = "AffectFriends AffectHeroes ",
    IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
    {Function = BBGetUnitPosition, Params = {UnitVar = "Unit", PositionVar = "UnitPos"}},
    {Function = BBGateCrossing150, Params = {FromVar = "UnitPos", ToVar = "UnitPos", GateVar = "GatePos", GateVarTable = "InstanceVars",
      GateFacingVar = "GateFrom", GateFacingVarTable = "InstanceVars", HalfWidth = 356.25, DistanceVar = "Apart"}},
    {Function = BBIf, Params = {Src1Var = "Apart", Value2 = 100, CompareOp = CO_LESS_THAN_OR_EQUAL}, SubBlocks = {
      {Function = BBIfNotHasBuff, Params = {OwnerVar = "Unit", CasterVar = "Owner", BuffName = "JayceAcceleratorChampionBuff"}, SubBlocks = {
        {Function = BBGetGameTime, Params = {SecondsVar = "Start", SecondsVarTable = "NextBuffVars"}},
        {Function = BBSetVarInTable, Params = {DestVar = "Speed", DestVarTable = "NextBuffVars", SrcVar = "Speed", SrcVarTable = "InstanceVars"}},
        {Function = BBSetVarInTable, Params = {DestVar = "SpeedTime", DestVarTable = "NextBuffVars", SrcVar = "SpeedTime", SrcVarTable = "InstanceVars"}},
        {Function = BBSpellBuffAdd, Params = {TargetVar = "Unit", AttackerVar = "Owner", BuffName = "JayceAcceleratorChampionBuff",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
          DurationVar = "SpeedTime", DurationVarTable = "InstanceVars", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false,
          IsHiddenOnClient = false}},
      }},
    }},
  }},
}

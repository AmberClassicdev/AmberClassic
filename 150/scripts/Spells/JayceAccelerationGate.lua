-- NOT RETAIL. Acceleration Gate, 1.0.0.150 (Jayce released in 1.0.0.140). The globals are the 150 file's. Jayce sets a gate at the clicked
-- point (at most the spell's cast range away) for Effect2 seconds; allied champions who pass through it gain Effect1 percent movement speed
-- that fades over Effect5 seconds (150 tooltip; JayceAcceleratorChampionBuff). The gate is this script's buff on Jayce, which holds the
-- point. "Passing through" is approximated: an allied champion within 150 of the gate's centre. The real gate is a line across the cast
-- direction (the RiotZed public source: 600 wide), which this file does not draw or test. The Shock Blast boost is not written.
SelfExecuteBuildingBlocks = {
  {Function = BBGetCastSpellTargetPos, Params = {DestVar = "TargetPos"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Reach", DataField = "CastRange"}},
  {Function = BBDistanceBetweenObjectAndPoint, Params = {DestVar = "Distance", ObjectVar = "Owner", PointVar = "TargetPos"}},
  {Function = BBFaceDirection, Params = {TargetVar = "Owner", LocationVar = "TargetPos"}},
  {Function = BBIf, Params = {Src1Var = "Distance", Src2Var = "Reach", CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBGetPointByUnitFacingOffset, Params = {UnitVar = "Owner", Distance = 0, DistanceVar = "Reach", OffsetAngle = 0, PositionVar = "TargetPos"}},
  }},
  {Function = BBSetVarInTable, Params = {DestVar = "GatePos", DestVarTable = "NextBuffVars", SrcVar = "TargetPos"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Speed", Effect = 1}},
  {Function = BBMath, Params = {Src1Var = "Speed", Src1Value = 0, Src2Value = 100, DestVar = "Speed", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE}},
  {Function = BBGetSpellEffect, Params = {DestVar = "SpeedTime", DestVarTable = "NextBuffVars", Effect = 5}},
  {Function = BBGetSpellEffect, Params = {DestVar = "GateTime", Effect = 2}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "TargetPos", EffectName = "jayce_accel_gate_start.troy", Flags = 0,
    EffectIDVar = "Gate", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JayceAccelerationGate", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "GateTime",
    BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
}
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "GatePos", RequiredVarTable = "InstanceVars"}},
}
BuffOnUpdateActionsBuildingBlocks = {
  {Function = BBSetVarInTable, Params = {DestVar = "GatePos", SrcVar = "GatePos", SrcVarTable = "InstanceVars"}},
  {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "GatePos", Range = 150, Flags = "AffectFriends AffectHeroes ",
    IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
    {Function = BBIfNotHasBuff, Params = {OwnerVar = "Unit", CasterVar = "Owner", BuffName = "JayceAcceleratorChampionBuff"}, SubBlocks = {
      {Function = BBGetGameTime, Params = {SecondsVar = "Start", SecondsVarTable = "NextBuffVars"}},
      {Function = BBSetVarInTable, Params = {DestVar = "Speed", DestVarTable = "NextBuffVars", SrcVar = "Speed", SrcVarTable = "InstanceVars"}},
      {Function = BBSetVarInTable, Params = {DestVar = "SpeedTime", DestVarTable = "NextBuffVars", SrcVar = "SpeedTime", SrcVarTable = "InstanceVars"}},
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Unit", AttackerVar = "Owner", BuffName = "JayceAcceleratorChampionBuff",
        BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Haste, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
        DurationVar = "SpeedTime", DurationVarTable = "InstanceVars", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false,
        IsHiddenOnClient = false}},
    }},
  }},
}

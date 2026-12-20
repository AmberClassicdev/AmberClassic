-- Ziggs, Hexplosive Minefield: the large bomb, landing at the field's centre (see ZiggsE.lua). NOT RETAIL: written for Amberline.
-- The mines are laid as Riot's server laid them (151 spectator replays 079770ba, 1c144f95 and 87004ffe, 118 fields; the 1.0.0.151 notes
-- change only Ziggs's passive): the end points of the eleven ZiggsE3 missiles are three mines 70 units from the centre 120 degrees apart
-- and eight 200 units out 45 degrees apart, the same in every field, and each field is turned by one random fraction r of a step: the
-- inner ring by 120 r degrees and the outer ring by 45 r degrees, counted from north (+z) toward east (+x), which is what
-- BBGetPointByUnitFacingOffset does on a placemarker that keeps its spawn facing. Measured: first inner mine at 90 - 120 r degrees of
-- atan2, first outer mine at 90 - 45 r, the two r equal to 0.3 degrees in all 118 fields.
-- The engine has no random number block: r is the bearing of a random point around the centre placemarker (BBGetRandomPointInAreaUnit,
-- BBGetOffsetAngle), which is uniform over the full turn.
local Lay = {
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Target", Distance = 0, DistanceVar = "Dist", OffsetAngle = 0,
      OffsetAngleVar = "Angle", PositionVar = "Spot" } },
  { Function = BBSpawnMinion, Params = { Name = "k", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "Spot",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Mine", GoldRedirectTargetVar = "Attacker" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Mine", AttackerVar = "Attacker", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
      DurationVar = "MineLife", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  -- ZiggsE3 is Data*ExtraSpell4 of Ziggs: extra slot 3.
  { Function = BBSpellCast, Params = { CasterVar = "Attacker", TargetVar = "Mine", PosVar = "Spot", EndPosVar = "Spot",
      OverrideCastPosition = true, OverrideCastPosVar = "Center", SlotNumber = 3, SlotType = ExtraSlots, OverrideForceLevel = 0,
      OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false,
      ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
}
TargetExecuteBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "Center" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Center", EffectName = "ZiggsE_mis_groundhit.troy", Flags = 0,
      EffectIDVar = "Particle", TargetObjectVar = "Nothing", TargetPosVar = "Center", SpecificUnitOnlyVar = "Nothing",
      SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
      FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  -- The mine placemarkers outlive the mines by a second, so a mine's buff always ends before its unit.
  { Function = BBGetSpellEffect, Params = { DestVar = "MineLife", SpellName = "ZiggsE", Effect = 3 } },
  { Function = BBMath, Params = { Src1Var = "MineLife", Src1Value = 0, Src2Value = 2, DestVar = "MineLife", MathOp = MO_ADD } },
  { Function = BBGetRandomPointInAreaUnit, Params = { TargetVar = "Target", Radius = 100, InnerRadius = 100, ResultVar = "TurnPoint" } },
  { Function = BBGetOffsetAngle, Params = { UnitVar = "Target", OffsetPointVar = "TurnPoint", OutputAngleVar = "Turn" } },
  { Function = BBMath, Params = { Src1Var = "Turn", Src1Value = 0, Src2Value = 180, DestVar = "Turn", MathOp = MO_ADD } },
  { Function = BBMath, Params = { Src1Var = "Turn", Src1Value = 0, Src2Value = 360, DestVar = "Turn", MathOp = MO_DIVIDE } },
  { Function = BBMath, Params = { Src1Var = "Turn", Src1Value = 0, Src2Value = 120, DestVar = "InnerTurn", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "Turn", Src1Value = 0, Src2Value = 45, DestVar = "OuterTurn", MathOp = MO_MULTIPLY } },
  { Function = BBSetVarInTable, Params = { DestVar = "Dist", SrcValue = 70 } },
  { Function = BBMath, Params = { Src1Var = "InnerTurn", Src1Value = 0, Src2Value = 0, DestVar = "Angle", MathOp = MO_ADD } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Lay },
  { Function = BBSetVarInTable, Params = { DestVar = "Dist", SrcValue = 70 } },
  { Function = BBMath, Params = { Src1Var = "InnerTurn", Src1Value = 0, Src2Value = 120, DestVar = "Angle", MathOp = MO_ADD } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Lay },
  { Function = BBSetVarInTable, Params = { DestVar = "Dist", SrcValue = 70 } },
  { Function = BBMath, Params = { Src1Var = "InnerTurn", Src1Value = 0, Src2Value = 240, DestVar = "Angle", MathOp = MO_ADD } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Lay },
  { Function = BBSetVarInTable, Params = { DestVar = "Dist", SrcValue = 200 } },
  { Function = BBMath, Params = { Src1Var = "OuterTurn", Src1Value = 0, Src2Value = 0, DestVar = "Angle", MathOp = MO_ADD } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Lay },
  { Function = BBSetVarInTable, Params = { DestVar = "Dist", SrcValue = 200 } },
  { Function = BBMath, Params = { Src1Var = "OuterTurn", Src1Value = 0, Src2Value = 45, DestVar = "Angle", MathOp = MO_ADD } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Lay },
  { Function = BBSetVarInTable, Params = { DestVar = "Dist", SrcValue = 200 } },
  { Function = BBMath, Params = { Src1Var = "OuterTurn", Src1Value = 0, Src2Value = 90, DestVar = "Angle", MathOp = MO_ADD } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Lay },
  { Function = BBSetVarInTable, Params = { DestVar = "Dist", SrcValue = 200 } },
  { Function = BBMath, Params = { Src1Var = "OuterTurn", Src1Value = 0, Src2Value = 135, DestVar = "Angle", MathOp = MO_ADD } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Lay },
  { Function = BBSetVarInTable, Params = { DestVar = "Dist", SrcValue = 200 } },
  { Function = BBMath, Params = { Src1Var = "OuterTurn", Src1Value = 0, Src2Value = 180, DestVar = "Angle", MathOp = MO_ADD } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Lay },
  { Function = BBSetVarInTable, Params = { DestVar = "Dist", SrcValue = 200 } },
  { Function = BBMath, Params = { Src1Var = "OuterTurn", Src1Value = 0, Src2Value = 225, DestVar = "Angle", MathOp = MO_ADD } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Lay },
  { Function = BBSetVarInTable, Params = { DestVar = "Dist", SrcValue = 200 } },
  { Function = BBMath, Params = { Src1Var = "OuterTurn", Src1Value = 0, Src2Value = 270, DestVar = "Angle", MathOp = MO_ADD } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Lay },
  { Function = BBSetVarInTable, Params = { DestVar = "Dist", SrcValue = 200 } },
  { Function = BBMath, Params = { Src1Var = "OuterTurn", Src1Value = 0, Src2Value = 315, DestVar = "Angle", MathOp = MO_ADD } },
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Lay },
}

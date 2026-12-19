-- Ziggs, Bouncing Bomb (Q), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The bomb is thrown at a point (at most the cast range away) and bounces twice along the same line; it explodes where it lands
-- as soon as an enemy stands there, else at the end of the third flight. Each flight is a homing missile at a placemarker, as the
-- release's own files say (ZiggsQ preloads TestCubeRender10Vision and ExpirationTimer, ZiggsQSpell/2/3 are its three flights).
-- The bounce lengths are fractions of the first throw (0.382 and 0.265), as measured from the live game by RiotZed (MIT,
-- content/kits/authored/ziggs.lua, kit.ziggs.q-bounce-traffic).
SelfExecuteBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "OwnerPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBDistanceBetweenPoints, Params = { DestVar = "Distance", Point1Var = "OwnerPos", Point2Var = "TargetPos" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Range", DataField = "CastRange" } },
  { Function = BBIf, Params = { Src1Var = "Distance", Src2Var = "Range", CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Distance", SrcVar = "Range" } },
  } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Distance", OffsetAngle = 0, PositionVar = "TargetPos" } },
  { Function = BBMath, Params = { Src1Var = "Distance", Src1Value = 0, Src2Value = 1.382, DestVar = "Second", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "Distance", Src1Value = 0, Src2Value = 1.647, DestVar = "Third", MathOp = MO_MULTIPLY } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Second", OffsetAngle = 0,
      PositionVar = "ZiggsQSecond", PositionVarTable = "CharVars" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Third", OffsetAngle = 0,
      PositionVar = "ZiggsQThird", PositionVarTable = "CharVars" } },
  { Function = BBSpawnMinion, Params = { Name = "k", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "TargetPos",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Landing", GoldRedirectTargetVar = "Attacker" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Landing", AttackerVar = "Attacker", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 3,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "ZiggsQFlight", DestVarTable = "CharVars", SrcValue = 1 } },
  -- ZiggsQSpell is Data*ExtraSpell5 of Ziggs: extra slot 4.
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Landing", PosVar = "TargetPos", EndPosVar = "TargetPos",
      OverrideCastPosition = false, SlotNumber = 4, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
      OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false } },
}

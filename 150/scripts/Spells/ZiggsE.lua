-- Ziggs, Hexplosive Minefield (E), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- A large bomb flies to the target point (ZiggsE2, at a placemarker, as the release's stubs preload) and scatters small mines around it
-- (ZiggsE3, one flight per mine); each mine (the buff ZiggsEMine on a placemarker) lasts Effect3 seconds and bursts on the first enemy that
-- steps on it: Effect1 + Coefficient * AP magic damage and a slow of Effect2 % for Effect4 seconds. Further mines of the same field deal
-- 40 % to that enemy (V1.0.0.135 patch notes; ZiggsESubsequent).
SelfExecuteBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "OwnerPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBDistanceBetweenPoints, Params = { DestVar = "Distance", Point1Var = "OwnerPos", Point2Var = "TargetPos" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Range", DataField = "CastRange" } },
  { Function = BBIf, Params = { Src1Var = "Distance", Src2Var = "Range", CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Range", OffsetAngle = 0,
        PositionVar = "TargetPos" } },
  } },
  { Function = BBSpawnMinion, Params = { Name = "k", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "TargetPos",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Landing", GoldRedirectTargetVar = "Attacker" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Landing", AttackerVar = "Attacker", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 3,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  -- Riot's server puts the buff ZiggsE2 on the landing unit as the bomb leaves: BuffAdd2 type 2 (combat enchancer), hidden, 1.5 s, caster
  -- Ziggs (151 spectator replays, 118 of 118 casts). It draws nothing.
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Landing", AttackerVar = "Attacker", BuffName = "ZiggsE2",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1,
      Duration = 1.5, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  -- ZiggsE2 is Data*ExtraSpell3 of Ziggs: extra slot 2.
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Landing", PosVar = "TargetPos", EndPosVar = "TargetPos",
      OverrideCastPosition = false, SlotNumber = 2, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
      OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false } },
}

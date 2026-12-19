-- NOT RETAIL. Twitch's Venom Cask, 1.0.0.150 (it replaced Debilitating Poison; the 150 client keeps only its preloads, a TestCubeRender10Vision
-- marker and ExpirationTimer). Same pattern as the 1.0.0.132 Graves Smoke Screen script: a hidden marker at the clicked point (no further
-- than the spell's cast range) and the cask, TwitchVenomCaskMissile (ExtraSpell2, extra slot 1), fired at it. The cask's landing does the rest.
SelfExecuteBuildingBlocks = {
  {Function = BBGetTeamID, Params = {TargetVar = "Owner", DestVar = "TeamID"}},
  {Function = BBGetCastSpellTargetPos, Params = {DestVar = "TargetPos"}},
  {Function = BBGetUnitPosition, Params = {UnitVar = "Owner", PositionVar = "OwnerPos"}},
  {Function = BBDistanceBetweenPoints, Params = {DestVar = "Distance", Point1Var = "TargetPos", Point2Var = "OwnerPos"}},
  {Function = BBFaceDirection, Params = {TargetVar = "Owner", LocationVar = "TargetPos"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "MaxRange", DataField = "CastRange"}},
  {Function = BBIf, Params = {Src1Var = "Distance", Src2Var = "MaxRange", CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBGetPointByUnitFacingOffset, Params = {UnitVar = "Owner", Distance = 0, DistanceVar = "MaxRange", OffsetAngle = 0, PositionVar = "TargetPos"}},
  }},
  {Function = BBSpawnMinion, Params = {Name = "k", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "TargetPos", Team = TEAM_NEUTRAL,
    TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true, IgnoreCollision = true, IsWard = false,
    Placemarker = true, VisibilitySize = 50, DestVar = "Cask", GoldRedirectTargetVar = "Attacker"}},
  {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Cask", PosVar = "TargetPos", EndPosVar = "TargetPos", OverrideCastPosition = false,
    SlotNumber = 1, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true,
    FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Cask", AttackerVar = "Attacker", BuffName = "ExpirationTimer", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars", TickRate = 0,
    CanMitigateDuration = false, IsHiddenOnClient = false}},
}
PreLoadBuildingBlocks = {
  {Function = BBPreloadSpell, Params = {Name = "twitchvenomcaskmissile"}},
}

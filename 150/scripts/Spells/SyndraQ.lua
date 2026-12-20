-- Syndra, Dark Sphere (Q), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- A sphere lands at the target point (SyndraQSpell, Data*ExtraSpell1: extra slot 0, to a placemarker as the stubs preload; its fixed travel
-- time is the 0.6 s delay) and deals Effect1 + Coefficient * AP magic damage within CastRadius; at rank 5 (Transcendent) champions take 15 %
-- more (release notes). The sphere then stays Effect2 seconds for Force of Will, Scatter the Weak and Unleashed Power.
-- What the client shows: the gathering sphere at the point is Syndra_Q_fall (Syndra_Q5_fall at rank 5), the _enemy name for the other team;
-- SyndraQ's stub preloads the four (RiotZed 4.17 plays the same pair at the cast, under its later names).
SelfExecuteBuildingBlocks = {
  -- SyndraQ carries the Instacast flag (SpellData Flags bit 2): the 1.0.0.150 client plays no clip for it, the server plays the data's
  -- AnimationName (Spell1), blended and unlocked (RiotZed 4.17 replays it from 4.14 captures, kit.authored.record-animation-replay).
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell1", TargetVar = "Owner", ScaleTime = 0, Loop = false, Blend = false, Lock = false } },
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "QLevel", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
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
  { Function = BBIf, Params = { Src1Var = "QLevel", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "TargetPos", EffectName = "Syndra_Q5_fall.troy",
        EffectNameForOtherTeam = "Syndra_Q5_fall_enemy.troy", Flags = 0, EffectIDVar = "Fall", EffectID2Var = "Fall2", TargetObjectVar = "Nothing",
        SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "TargetPos", EffectName = "Syndra_Q_fall.troy",
        EffectNameForOtherTeam = "Syndra_Q_fall_enemy.troy", Flags = 0, EffectIDVar = "Fall", EffectID2Var = "Fall2", TargetObjectVar = "Nothing",
        SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBSpawnMinion, Params = { Name = "k", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "TargetPos",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Landing", GoldRedirectTargetVar = "Attacker" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Landing", AttackerVar = "Attacker", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 3,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Landing", PosVar = "TargetPos", EndPosVar = "TargetPos",
      OverrideCastPosition = false, SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
      OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false } },
}

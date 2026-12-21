-- Viktor, Death Ray (E). NOT RETAIL: written for Amberline (150/scripts/README.md). The 1.0.0.132 script moved a unit along the line and struck
-- around it every 0.25 s. 1.0.0.150 fires a missile instead: its character file names ViktorDeathRayFixMissile (speed 780, width 80,
-- Viktor_DeathRay_Fix_Mis.troy) as Viktor's first extra spell, and the 1.0.0.150 stub of this script is the one of ViktorDeathRayFix.
-- Riot's server in a 1.0.0.148 game (102 casts; no patch note names Viktor from 1.0.0.142 to 1.0.0.150): Spell3; a TestCubeRender where the line
-- starts, turned to its end; the missile from there, 700 long and 780 per second in 102 of 102; then ViktorEntropicBeam_beam bound to and aimed
-- at Viktor, on no bone and never removed. ViktorEntropicBeam_tar and _tar_beam, which the stub still preloads, went out on none of them.
NotSingleTargetSpell = false
DoesntTriggerSpellCasts = false
IsDamagingSpell = true
SelfExecuteBuildingBlocks = {
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell3", TargetVar = "Owner", ScaleTime = 0, Loop = false, Blend = false, Lock = false } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPosStart" } },
  { Function = BBGetCastSpellDragEndPos, Params = { DestVar = "TargetPosEnd" } },
  { Function = BBSpawnMinion, Params = { Name = "TestCubeRender", Skin = "TestCubeRender", AiScript = "idle.lua", PosVar = "TargetPosStart",
      Team = TEAM_CASTER, TeamVar = "TeamID", Stunned = false, Rooted = false, Silenced = false, Invulnerable = false, MagicImmune = true,
      IgnoreCollision = true, IsWard = false, Placemarker = true, VisibilitySize = 0, DestVar = "Start", GoldRedirectTargetVar = "Owner" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Start", AttackerVar = "Attacker", BuffName = "ViktorExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2.5,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBFaceDirection, Params = { TargetVar = "Start", LocationVar = "TargetPosEnd" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Start", Distance = 700, OffsetAngle = 0, PositionVar = "TargetPosEnd" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "TargetPosEnd", EndPosVar = "TargetPosEnd",
      OverrideCastPosition = true, OverrideCastPosVar = "TargetPosStart", SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 1,
      OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "ViktorEntropicBeam_beam.troy", Flags = 0, EffectIDVar = "Beam",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
}

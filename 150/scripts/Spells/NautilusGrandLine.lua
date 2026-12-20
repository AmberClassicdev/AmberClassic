-- Nautilus, Depth Charge (R), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- "Nautilus launches a depth charge towards a target that picks up speed as it travels. This charge knocks up all enemies it encounters
-- while traveling and explodes on impact, stunning the target and launching them into the air" (release notes V1.0.0.134). Enemies on
-- its way take Effect1 + Coefficient * AP and are knocked up for 0.5 s; the target takes Effect2 + Coefficient2 * AP and is knocked up
-- and stunned for Effect5 seconds (150 data and release text).
-- The charge is a unit, as the 150 stub says (it preloads the character TestCubeRender, ExpirationTimer, NautilusGrandLineTracker and
-- NautilusGrandLineHit): a TestCubeRender spawned under Nautilus carries NautilusGrandLineTracker, which chases the target, leaves the
-- sequence impacts where it is and erupts when it reaches it. The target carries NautilusGrandLineTarget (its two indicators) meanwhile:
-- added at the cast start by CharScriptNautilus (as Riot's server), renewed here for the run.
-- Reconstruction, after the traffic of Riot's server noted by RiotZed (git.riotzed.com/RiotZed/server-public, MIT,
-- brain/claims/kit.nautilus.r-traffic.md: a GrandLineSeeker TestCubeRender spawned at the end of the cast that chased the target with
-- follow dashes at 275, 379, 496 and 625, the sequence impact pairs bound to nothing at the seeker): the speed law and its cadence are
-- in NautilusGrandLineTracker.lua.
TargetExecuteBuildingBlocks = {
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Start" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpawnMinion, Params = { Name = "GrandLineSeeker", Skin = "TestCubeRender", AiScript = "idle.lua", PosVar = "Start",
      Team = TEAM_CASTER, TeamVar = "TeamID", Stunned = false, Rooted = false, Silenced = true, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Seeker", GoldRedirectTargetVar = "Owner" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Level", SrcVar = "Level" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Prey", SrcVar = "Target" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "NautilusGrandLineTarget",
      BuffAddType = BUFF_RENEW_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1,
      Duration = 5, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Seeker", AttackerVar = "Owner", BuffName = "NautilusGrandLineTracker",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
      Duration = 5, BuffVarsTable = "NextBuffVars", TickRate = 0.05, CanMitigateDuration = false, IsHiddenOnClient = true } },
}

-- NOT RETAIL. Vilemaw's Smash (TTSpiderbossSmash; 1.0.0.150, the new Twisted Treeline): "his short ranged AoE slam attacks" (LoL wiki, page
-- Vilemaw, revision of 19 October 2012). TT_ActionTimer2 adds this buff to Vilemaw with the position of the champion it slams (SmashPos).
-- The stub preloads testcube and TT_SpiderbossSmashCaster: a TestCube placemarker stands at the point and carries the slam's warning
-- (TT_SpiderbossSmashCaster, the Baron's Propel geyser of 1.0.0.132: PropelTimer's placemarker and PropelSpellCaster). Vilemaw plays Smash_1 (the
-- AnimationName of TT_SpiderbossSmashLine, the only Smash record). Reconstruction: the warning lasts PropelSpellCaster's 2.1 s (the stub's
-- AutoBuffActivateEffect is that buff's PropelGeyser.troy), and this carrier buff lasts as long.
OnBuffActivateBuildingBlocks = {
  { Function = BBPlayAnimation, Params = { AnimationName = "Smash_1", TargetVar = "Owner", ScaleTime = 0, Loop = false, Blend = false, Lock = false } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpawnMinion, Params = { Name = "TestCube", Skin = "TestCube", AiScript = "idle.lua", PosVar = "SmashPos", PosVarTable = "InstanceVars",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Cube", GoldRedirectTargetVar = "Owner" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Cube", AttackerVar = "Owner", BuffName = "TT_SpiderbossSmashCaster", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 2.1, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
}

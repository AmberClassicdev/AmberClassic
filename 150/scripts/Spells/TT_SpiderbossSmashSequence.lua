-- NOT RETAIL. Vilemaw's Smash (TTSpiderbossSmash; 1.0.0.150, the new Twisted Treeline): "his short ranged AoE slam attacks" (LoL wiki, page
-- Vilemaw, revision of 19 October 2012); "Another attack is similar to Evelynn's hate spike, in which his basic attacks result in a line that goes
-- out" (mobafire guide, January 2013). TT_ActionTimer / TT_ActionTimer2 add this buff with the aim's animation (SmashAnim) and side (SmashAngle).
-- The stub preloads testcube and TT_SpiderbossSmashCaster.
-- What Riot's server sent (replay 1.0.0.151 0b45a6be, three Smashes at Galio 33 degrees to Vilemaw's left): PlayAnimation Smash_2 on Vilemaw, no
-- cast answer, and in the same step TT_SpiderbossSmashCaster on three hidden units (never created on the client) for 1.25, 1.5 and 1.75 s; as
-- each ends, TT_Spider_Hit_Ground.troy at its point, 410, 491 and 573 from Vilemaw's centre on a line 34.5 degrees to the side of Vilemaw's
-- facing (the same three points each time: Vilemaw does not turn). Each point gets a TestCube placemarker here; this carrier buff lasts until
-- the first slam.
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Anim", SrcVar = "SmashAnim", SrcVarTable = "InstanceVars" } },
  { Function = BBIf, Params = { Src1Var = "Anim", Value2 = "Smash_2", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Smash_2", TargetVar = "Owner", ScaleTime = 0, Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Anim", Value2 = "Smash_3", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Smash_3", TargetVar = "Owner", ScaleTime = 0, Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBElse, Params = { }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Smash_1", TargetVar = "Owner", ScaleTime = 0, Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 410, OffsetAngle = 0, OffsetAngleVar = "SmashAngle",
      OffsetAngleVarTable = "InstanceVars", PositionVar = "Point1", PositionVarTable = "NextBuffVars" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 491, OffsetAngle = 0, OffsetAngleVar = "SmashAngle",
      OffsetAngleVarTable = "InstanceVars", PositionVar = "Point2", PositionVarTable = "NextBuffVars" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 573, OffsetAngle = 0, OffsetAngleVar = "SmashAngle",
      OffsetAngleVarTable = "InstanceVars", PositionVar = "Point3", PositionVarTable = "NextBuffVars" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 316.5, OffsetAngle = 0, OffsetAngleVar = "SmashAngle",
      OffsetAngleVarTable = "InstanceVars", PositionVar = "LineMiddle", PositionVarTable = "NextBuffVars" } },
  -- The first slam strikes the whole line (TT_SpiderbossSmashCaster, Strikes); the two others only show their ground hit.
  { Function = BBSpawnMinion, Params = { Name = "TestCube", Skin = "TestCube", AiScript = "idle.lua", PosVar = "Point1", PosVarTable = "NextBuffVars",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Cube1", GoldRedirectTargetVar = "Owner" } },
  { Function = BBSpawnMinion, Params = { Name = "TestCube", Skin = "TestCube", AiScript = "idle.lua", PosVar = "Point2", PosVarTable = "NextBuffVars",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Cube2", GoldRedirectTargetVar = "Owner" } },
  { Function = BBSpawnMinion, Params = { Name = "TestCube", Skin = "TestCube", AiScript = "idle.lua", PosVar = "Point3", PosVarTable = "NextBuffVars",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Cube3", GoldRedirectTargetVar = "Owner" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Strikes", DestVarTable = "NextBuffVars", SrcValue = true } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Cube1", AttackerVar = "Owner", BuffName = "TT_SpiderbossSmashCaster", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 1.25, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "Strikes", DestVarTable = "NextBuffVars", SrcValue = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Cube2", AttackerVar = "Owner", BuffName = "TT_SpiderbossSmashCaster", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 1.5, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "Strikes", DestVarTable = "NextBuffVars", SrcValue = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Cube3", AttackerVar = "Owner", BuffName = "TT_SpiderbossSmashCaster", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 1.75, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
}

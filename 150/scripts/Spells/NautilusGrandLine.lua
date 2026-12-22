-- Nautilus, Depth Charge (R), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- "Nautilus launches a depth charge towards a target that picks up speed as it travels. This charge knocks up all enemies it encounters
-- while traveling and explodes on impact, stunning the target and launching them into the air" (release notes V1.0.0.134). Enemies on
-- its way take Effect1 + Coefficient * AP and are knocked up for 0.5 s; the target takes Effect2 + Coefficient2 * AP and is knocked up
-- and stunned for Effect5 seconds (150 data and release text).
-- The charge is a unit, as the 150 stub says (it preloads the character TestCubeRender, ExpirationTimer, NautilusGrandLineTracker and
-- NautilusGrandLineHit): a TestCubeRender spawned in front of Nautilus carries NautilusGrandLineTracker, which chases the target, leaves the
-- sequence impacts where it is and erupts when it reaches it. The target carries NautilusGrandLineTarget (its two indicators) meanwhile:
-- added at the cast start by CharScriptNautilus (as Riot's server), renewed here for the run.
-- The charge appears 350 in front of Nautilus, who faces his target (25 of 25 casts of Riot's 1.0.0.151 and 152 replays 079770ba and 432f12ba,
-- 346 to 351 between the two points of the first impact; RiotZed notes the same unit, brain/claims/kit.nautilus.r-traffic.md), hits the enemies
-- already around it, and leaves a first pair of sequence impacts there, aimed at Nautilus. The rest is in NautilusGrandLineTracker.lua.
TargetExecuteBuildingBlocks = {
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 350, OffsetAngle = 0, PositionVar = "Start" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpawnMinion, Params = { Name = "GrandLineSeeker", Skin = "TestCubeRender", AiScript = "idle.lua", PosVar = "Start",
      Team = TEAM_CASTER, TeamVar = "TeamID", Stunned = false, Rooted = false, Silenced = true, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Seeker", GoldRedirectTargetVar = "Owner" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Level", SrcVar = "Level" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Prey", SrcVar = "Target" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "NautilusGrandLineTarget",
      BuffAddType = BUFF_RENEW_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1,
      Duration = 5, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Seeker", Range = 210, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Unit", Src2Var = "Target", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBGetBuffCountFromCaster, Params = { DestVar = "Count", TargetVar = "Unit", CasterVar = "Owner", BuffName = "NautilusGrandLineHit" } },
      { Function = BBIf, Params = { Src1Var = "Count", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Level", SrcVar = "Level" } },
        { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Away", SrcValue = 0 } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "NautilusGrandLineHit",
            BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
            Duration = 5, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
      } },
    } },
  } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "NautilusSkin" } },
  { Function = BBIf, Params = { Src1Var = "NautilusSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_astro_r_sequence_impact.troy", BindObjectVar = "Nothing", PosVar = "Start", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_astro_r_sequence_impact_02.troy", BindObjectVar = "Nothing", PosVar = "Start", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_R_sequence_impact.troy", BindObjectVar = "Nothing", PosVar = "Start", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_R_sequence_impact_02.troy", BindObjectVar = "Nothing", PosVar = "Start", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
  } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Prey", SrcVar = "Target" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Seeker", AttackerVar = "Owner", BuffName = "NautilusGrandLineTracker",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
      Duration = 5, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
}

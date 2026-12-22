-- Lulu, as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Pix, Faerie Companion: Pix is a LuluFaerie unit of Lulu's team that nothing can target (the buff LuluRobotBuddyPassive on it, a buff of the 150 client). It follows Lulu, or the unit
-- Help, Pix! sent it to, and when the unit it is with attacks, it fires three LuluPassiveMissile bolts at the target (LuluPassive,
-- LuluFaerieAttackAid, LuluFaerieMultishot).
-- Reconstruction (RiotZed 4.17, MIT, content/kits/authored/lulu.lua): Pix walks to a point 120 units to the side of the unit it follows
-- (here a placemarker it is ordered to), at that unit's speed, and is put back beside it when it is more than 2000 away.
CharOnActivateBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "OwnerPos" } },
  -- Riot's 1.0.0.150/151 replays (3 of 3 games where Lulu's spawn is recorded): Pix is a SpawnPet 0x36 named "RobotBuddy", skin LuluFaerie
  -- with Lulu's skin number, rank 1, 25000 s, buff LuluBuddyPassive, items copied, AI LuluFairyAI.lua (the 150 client's AI script).
  -- Nothing hits or targets it: LuluRobotBuddyPassive keeps it untargetable, invulnerable, magic immune, silenced and ghosted.
  { Function = BBSpawnPet, Params = { Name = "RobotBuddy", Skin = "LuluFaerie", Buff = "LuluBuddyPassive", Duration = 25000,
      PosVar = "OwnerPos", HealthBonus = 0, DamageBonus = 0, AiScript = "LuluFairyAI.lua", DestVar = "Pix" } },
  { Function = BBSpawnMinion, Params = { Name = "k", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "OwnerPos",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Anchor", GoldRedirectTargetVar = "Owner" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Pix", DestVarTable = "CharVars", SrcVar = "Pix" } },
  { Function = BBSetVarInTable, Params = { DestVar = "PixAnchor", DestVarTable = "CharVars", SrcVar = "Anchor" } },
  { Function = BBSetVarInTable, Params = { DestVar = "PixTarget", DestVarTable = "CharVars", SrcVar = "Owner" } },
  { Function = BBSetVarInTable, Params = { DestVar = "PixAway", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "PixUntil", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Pix", AttackerVar = "Owner", BuffName = "LuluRobotBuddyPassive", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "LuluPassive", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 250000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  -- Her run by her speed.
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "LuluPassiveRun", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
      Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}

-- Zyra, Rise of the Thorns (passive), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- When Zyra dies, a thorn rises where she fell and 2 s later fires one bolt (ZyraPassiveDeathMissile, Data*ExtraSpell6: extra slot 5)
-- dealing 99 + 25 per level of hers true damage to the enemies on its line. Reconstruction: retail lets the player aim the bolt while
-- dead (a zombie state this server does not give the client); here it flies at the closest enemy champion within its CastRange, and
-- is not fired when there is none. The figures: 124 to 549 by level, as the V1.0.0.153 notes put it ("Damage reduced to 100-440 from
-- 124-549", LoL Wikia, V1.0.0.153; with the speed 2200 -> 1900 and width 90 -> 70; the 1.0.0.150 data still has 2200 and 90) and LoL
-- Wikia, Zyra, rev 1462816 (2012-11-12): 99 + 25 x level. Today's patch history rounds it to 125-550.
BuffOnDeathBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "DeathPos" } },
  { Function = BBSpawnMinion, Params = { Name = "k", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "DeathPos",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Thorn", GoldRedirectTargetVar = "Owner" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Thorn", AttackerVar = "Owner", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2.5,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Thorn", AttackerVar = "Owner", BuffName = "ZyraPassiveDeathManager",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
}

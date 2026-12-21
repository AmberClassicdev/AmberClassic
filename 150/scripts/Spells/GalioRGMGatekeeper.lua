-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Righteous Gust's missile of Gatekeeper Galio (Patches/GalioRighteousGust.lua). Its record is GalioRighteousGustMissile's with the skin's
-- effects, and its stub's BuffName is GalioRighteousGustMissile: along its way it leaves the same wind runes, which that script runs.
SpellOnMissileUpdateBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetCastInfo, Params = { DestVar = "Level", Info = GetCastSpellLevelPlusOne } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBSetVarInTable, Params = { DestVar = "MoveSpeedMod", DestVarTable = "NextBuffVars", SrcValue = 0, SrcValueByLevel = { 0.2, 0.28, 0.36, 0.44, 0.52 } } },
  { Function = BBSpawnMinion, Params = { DestVar = "Other3", Name = "RighteousGust", Skin = "TestCube", AiScript = "idle.lua", PosVar = "MissilePosition", Team = TEAM_UNKNOWN, TeamVar = "TeamID", Stunned = false, Rooted = false, Silenced = false, Invulnerable = false, MagicImmune = false, IgnoreCollision = true, IsWard = false, Placemarker = true, VisibilitySize = 100, GoldRedirectTargetVar = "Nothing" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Other3", LocationVar = "TargetPos" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Other3", AttackerVar = "Owner", BuffName = "GalioRighteousGustMissile", BuffAddType = BUFF_RENEW_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 5, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}

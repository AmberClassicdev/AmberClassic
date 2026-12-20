-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Blade Waltz in progress (see FioraDance): the locks, and fiora_dance_cas.troy on Fiora (the only effect the 150 file of this buff
-- preloads). Riot's 1.0.0.150/151 servers never sent this buff (77 replays): they created Fiora_Dance_cas on Fiora with the first
-- strike's cast and killed it with the last strike, so only the effect goes out (an Internal buff never reaches the client).
-- Riot's server also hid Fiora's health bar for the dance (ShowHealthBar 0xCB, show 0, just before the first strike's cast) and showed it
-- again with the last strike, just before killing Fiora_Dance_cas (1.0.0.151 replays 787ad450 and 8356812b, 3 dances checked; Fiora has no
-- 1.0.0.151 change).
-- The strikes are FioraDanceStrike's.
OnBuffActivateBuildingBlocks = {
  { Function = BBShowHealthBar, Params = { UnitVar = "Owner", Show = false } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "fiora_dance_cas.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Cas", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanCast, TargetVar = "Owner", SrcValue = false } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanCast, TargetVar = "Owner", SrcValue = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBShowHealthBar, Params = { UnitVar = "Owner", Show = true } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Cas", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanCast, TargetVar = "Owner", SrcValue = true } },
}

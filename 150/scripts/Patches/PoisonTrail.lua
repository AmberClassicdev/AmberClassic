-- NOT RETAIL. PoisonTrail (1.0.0.132 script, Singed's Q). 1.0.0.150 draws the tank's torch from its script, not shipped, in two versions: Riot's
-- server sent Acidtrail_buf.troy and, for the other team, Acidtrail_buf_red.troy, both bound to Singed on bag_b (1.0.0.150/151 replays: 230 and
-- 67). The 132 file shows the first to everyone. Server torch taken over as in DarkBindingMissile.lua.
Patches = {
  { Global = "AutoBuffActivateEffect", Value = "" },
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TankTeam150" } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Acidtrail_buf.troy", Flags = 0, EffectIDVar = "TankTorch150",
        EffectIDVarTable = "InstanceVars", EffectNameForOtherTeam = "Acidtrail_buf_red.troy", EffectID2Var = "TankTorch150Red",
        EffectID2VarTable = "InstanceVars", FOWTeamOverrideVar = "TankTeam150", BoneName = "bag_b", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "TankTorch150", EffectIDVarTable = "InstanceVars" } },
  } },
}

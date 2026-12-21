-- NOT RETAIL. AstralBlessing (1.0.0.132 script, Soraka's W). 1.0.0.150 draws the blessing's torch from its script, not shipped: Riot's server sent
-- soraka_astralBless_buf.troy bound to the ally with flag 0x100, the holder's resource bound to the effect (1.0.0.150/151 replays: 340 of 340,
-- flags 0x120). Server torch taken over as in DarkBindingMissile.lua.
Patches = {
  { Global = "AutoBuffActivateEffect", Value = "" },
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "soraka_astralBless_buf.troy", Flags = 0, EffectIDVar = "BlessTorch150",
        EffectIDVarTable = "InstanceVars", BindFlexToOwnerPAR = true, SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "BlessTorch150", EffectIDVarTable = "InstanceVars" } },
  } },
}

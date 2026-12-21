-- NOT RETAIL. olafSlow (1.0.0.132 script, the slow of Undertow). 1.0.0.150 draws both torches from its script, not shipped: Riot's server sent
-- olaf_waterLog_Slow.troy and olaf_waterLog_debuf.troy bound to and aimed at the slowed unit, without a bone (1.0.0.150/151 replays: 961 of 961 of
-- each); the 132 file hangs the second on root. Server torches taken over as in DarkBindingMissile.lua.
Patches = {
  { Global = "AutoBuffActivateEffect", Value = "" },
  { Global = "AutoBuffActivateEffect2", Value = "" },
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "olaf_waterLog_Slow.troy", Flags = 0, EffectIDVar = "SlowTorch150",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "olaf_waterLog_debuf.troy", Flags = 0, EffectIDVar = "DebufTorch150",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SlowTorch150", EffectIDVarTable = "InstanceVars" } },
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "DebufTorch150", EffectIDVarTable = "InstanceVars" } },
  } },
}

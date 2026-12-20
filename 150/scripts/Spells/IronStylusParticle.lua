-- NOT RETAIL. Locket of the Iron Solari's aura on its holder (1.0.0.150): the release's stub shows it as IronStylusAura and preloads
-- rallyingbanner_itm.troy, the effect Riot's replays (151) create on the holder when the buff appears. Same +15 Health Regen per 5 seconds as the
-- allies' IronStylusAura (the item's description in the 1.0.0.150 client text: "nearby allied Champions"; the holder's own share is a choice, as
-- the 1.0.0.132 Aegis of the Legion gives its holder the same bonus as its allies).
OnBuffActivateBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "rallyingbanner_itm.troy", Flags = 0, EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncFlatHPRegenMod, TargetVar = "Owner", Delta = 3 } },
}
